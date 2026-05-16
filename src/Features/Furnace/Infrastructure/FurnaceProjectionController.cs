using System.Collections.Generic;
using PostSteel.Core.Logging;
using PostSteel.Features.Furnace.Application;
using PostSteel.Features.Furnace.Domain;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace PostSteel.Features.Furnace.Infrastructure;

public readonly record struct ProjectionToggleResult(bool IsActive, bool IsValid, int MissingCount, int WrongCount);

public sealed class FurnaceProjectionController
{
    private const int HighlightId = 724901;
    private static readonly int WrongBlockColor = ColorUtil.ColorFromRgba(215, 94, 94, 64);

    private readonly ICoreClientAPI _capi;
    private readonly ICrucibleFurnaceStructureValidator _validator;
    private long _sessionNumber;
    private bool _hasActiveHighlight;
    private BlockPos? _activeHatchPos;
    private string? _activeHatchFacingCode;

    public FurnaceProjectionController(ICoreClientAPI capi, ICrucibleFurnaceStructureValidator validator)
    {
        _capi = capi;
        _validator = validator;
    }

    public ProjectionToggleResult ToggleFromHatch(BlockPos hatchPos, BlockFacing hatchFacing)
    {
        if (IsSameToggleTarget(hatchPos, hatchFacing))
        {
            PostSteelLog.Debug(
                "Projection toggle off requested: hatch={0}, hatchFacing={1}.",
                PostSteelLog.Pos(hatchPos),
                hatchFacing.Code);
            ClearHighlight();
            _activeHatchPos = null;
            _activeHatchFacingCode = null;
            return new ProjectionToggleResult(false, true, 0, 0);
        }

        BlockFacing structureFacing = hatchFacing.Opposite;
        BlockPos anchorPos = ResolveAnchorPosFromHatch(hatchPos, structureFacing);
        StructureDiagnosticReport report = _validator.Diagnose(_capi.World.BlockAccessor, anchorPos, structureFacing);
        _sessionNumber++;

        List<BlockPos> positions = new();
        List<int> colors = new();
        int missingCount = 0;
        int wrongCount = 0;
        foreach (StructureDiagnosticCell cell in report.Cells)
        {
            if (cell.Status == StructureCellStatus.Missing)
            {
                missingCount++;
                positions.Add(cell.Position);
                colors.Add(ResolveMissingColor(cell));
            }
            else if (cell.Status == StructureCellStatus.WrongBlock)
            {
                wrongCount++;
                positions.Add(cell.Position);
                colors.Add(WrongBlockColor);
            }
        }

        if (_capi.World.Player != null)
        {
            _capi.World.HighlightBlocks(_capi.World.Player, HighlightId, positions, colors);
            _hasActiveHighlight = true;
        }

        PostSteelLog.Debug(
            "Projection session #{0} started: hatch={1}, hatchFacing={2}, structureFacing={3}, anchor={4}, valid={5}, missing={6}, wrong={7}, highlighted={8}, cells={9}.",
            _sessionNumber,
            PostSteelLog.Pos(hatchPos),
            hatchFacing.Code,
            structureFacing.Code,
            PostSteelLog.Pos(anchorPos),
            report.IsValid,
            missingCount,
            wrongCount,
            positions.Count,
            report.Cells.Count);

        _activeHatchPos = hatchPos.Copy();
        _activeHatchFacingCode = hatchFacing.Code;
        return new ProjectionToggleResult(true, report.IsValid, missingCount, wrongCount);
    }

    public void Dispose()
    {
        ClearHighlight();
        _activeHatchPos = null;
        _activeHatchFacingCode = null;
    }

    private void ClearHighlight()
    {
        if (!_hasActiveHighlight || _capi.World.Player == null)
        {
            return;
        }

        _capi.World.HighlightBlocks(_capi.World.Player, HighlightId, new List<BlockPos>());
        _hasActiveHighlight = false;
        PostSteelLog.Debug("Projection session #{0} highlight cleared.", _sessionNumber);
    }

    private int ResolveMissingColor(StructureDiagnosticCell cell)
    {
        foreach (string expectedCode in StructureSymbolMapper.ExpectedCodes(cell.Symbol))
        {
            Block? expectedBlock = ResolveExpectedBlock(expectedCode);
            if (expectedBlock == null)
            {
                continue;
            }

            int color = expectedBlock.GetColor(_capi, cell.Position);
            color &= ~(255 << 24);
            color |= 96 << 24;
            return color;
        }

        return ColorUtil.ToRgba(96, 180, 180, 180);
    }

    private Block? ResolveExpectedBlock(string expectedCode)
    {
        if (expectedCode.EndsWith("-*", System.StringComparison.Ordinal))
        {
            string prefix = expectedCode[..^2];
            foreach (Block block in _capi.World.Blocks)
            {
                string code = block.Code?.ToString() ?? string.Empty;
                if (code.StartsWith(prefix + "-", System.StringComparison.Ordinal))
                {
                    return block;
                }
            }

            return null;
        }

        return _capi.World.GetBlock(new AssetLocation(expectedCode));
    }

    private bool IsSameToggleTarget(BlockPos hatchPos, BlockFacing hatchFacing)
    {
        if (!_hasActiveHighlight || _activeHatchPos == null || _activeHatchFacingCode == null)
        {
            return false;
        }

        return _activeHatchPos.Equals(hatchPos) && _activeHatchFacingCode == hatchFacing.Code;
    }

    private static BlockPos ResolveAnchorPosFromHatch(BlockPos hatchPos, BlockFacing structureFacing)
    {
        const int hatchDxFromAnchor = 0;
        const int hatchDzFromAnchor = 1;
        (int rx, int rz) = StructureRotation.Rotate(hatchDxFromAnchor, hatchDzFromAnchor, structureFacing);
        return new BlockPos(hatchPos.X - rx, hatchPos.Y, hatchPos.Z - rz);
    }
}

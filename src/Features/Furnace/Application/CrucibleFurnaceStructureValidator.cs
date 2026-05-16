using PostSteel.Features.Furnace.Domain;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Application;

public sealed class CrucibleFurnaceStructureValidator : ICrucibleFurnaceStructureValidator
{
    public StructureValidationResult Validate(IBlockAccessor blockAccessor, BlockPos anchorPos)
    {
        foreach (BlockFacing facing in BlockFacing.HORIZONTALS)
        {
            StructureDiagnosticReport report = Diagnose(blockAccessor, anchorPos, facing);
            if (report.IsValid)
            {
                return StructureValidationResult.Valid(facing);
            }
        }

        return StructureValidationResult.Invalid("No matching structure orientation found.");
    }

    public StructureDiagnosticReport Diagnose(IBlockAccessor blockAccessor, BlockPos anchorPos, BlockFacing facing)
    {
        List<StructureDiagnosticCell> cells = new();
        bool isValid = true;

        for (int y = 0; y < CrucibleFurnaceStructureContract.SizeY; y++)
        {
            string[] layer = CrucibleFurnaceStructureContract.LayersBottomToTop[y];

            for (int z = 0; z < CrucibleFurnaceStructureContract.SizeZ; z++)
            {
                string row = layer[z];
                for (int x = 0; x < CrucibleFurnaceStructureContract.SizeX; x++)
                {
                    int dx = x - CrucibleFurnaceStructureContract.AnchorX;
                    int dy = y - (CrucibleFurnaceStructureContract.AnchorY - 1);
                    int dz = z - CrucibleFurnaceStructureContract.AnchorZ;

                    (int rx, int rz) = StructureRotation.Rotate(dx, dz, facing);
                    BlockPos worldPos = new(anchorPos.X + rx, anchorPos.Y + dy, anchorPos.Z + rz);
                    char symbol = row[x];

                    if (x == CrucibleFurnaceStructureContract.AnchorX && y == CrucibleFurnaceStructureContract.AnchorY - 1 && z == CrucibleFurnaceStructureContract.AnchorZ)
                    {
                        // Anchor cell can contain either air or the controller block itself; skip from diagnostics.
                        continue;
                    }

                    Block block = blockAccessor.GetBlock(worldPos);
                    StructureCellStatus status = ResolveStatus(symbol, block);
                    if (status != StructureCellStatus.Ok)
                    {
                        isValid = false;
                    }

                    cells.Add(new StructureDiagnosticCell
                    {
                        Position = worldPos.Copy(),
                        Symbol = symbol,
                        Status = status,
                        ActualBlockCode = block.Code?.ToString()
                    });
                }
            }
        }

        return new StructureDiagnosticReport
        {
            AnchorPos = anchorPos.Copy(),
            Facing = facing,
            Cells = cells,
            IsValid = isValid
        };
    }

    private static StructureCellStatus ResolveStatus(char symbol, Block block)
    {
        if (StructureSymbolMapper.Matches(symbol, block))
        {
            return StructureCellStatus.Ok;
        }

        return block.Id == 0 ? StructureCellStatus.Missing : StructureCellStatus.WrongBlock;
    }

}

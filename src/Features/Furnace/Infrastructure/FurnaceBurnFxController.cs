using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using PostSteel.Core.Logging;
using PostSteel.Features.Furnace.Application;
using PostSteel.Features.Furnace.Domain;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Infrastructure;

/// <summary>
/// Клиентский FX горения: частицы и/или подсветка слоёв Y4/Y8.
/// Подсветка — верифицированный контроль координат; описание: <c>docs/FURNACE_LIFT_FX_HIGHLIGHTS.md</c>.
/// </summary>
public sealed class FurnaceBurnFxController
{
    private const string AgentNdjsonPath = @"d:\Programs\VintageStory\Modding\vs-moding-workspace\debug-877721.log";
    private static long _lastAgentCoordLogMs;

    private readonly ICoreClientAPI _capi;
    private readonly ICrucibleFurnaceStructureValidator _validator;

    private readonly HashSet<string> _effectAnchors = new();
    private double _soundAccum;

    public FurnaceBurnFxController(ICoreClientAPI capi, ICrucibleFurnaceStructureValidator validator)
    {
        _capi = capi;
        _validator = validator;
    }

    public void SetEffectAnchor(BlockPos? anchor)
    {
        _effectAnchors.Clear();
        if (anchor != null)
        {
            _effectAnchors.Add(AnchorKey(anchor));
            FurnaceParticleDiagnostics.Immediate("effect anchor set at {0}", PostSteelLog.PosSpawnRelative(_capi, anchor));
        }
        else
        {
            FurnaceParticleDiagnostics.Immediate("effect anchor cleared");
            ClearBurnLiftHighlights();
        }
    }

    public void OnClientFxTick(float dt, FurnaceTempSnapshotPacket? lastSnapshotForMonitoredAnchor)
    {
        if (_effectAnchors.Count == 0)
        {
            ClearBurnLiftHighlights();
            return;
        }

        IClientWorldAccessor world = _capi.World;
        IPlayer? player = world.Player;
        if (player?.Entity == null || !player.Entity.Alive)
        {
            FurnaceParticleDiagnostics.Throttled(_capi, "fx:no-player", "skip FX tick: no alive player entity");
            return;
        }

        EntityPos epos = player.Entity.Pos;
        Vec3d playerPos = epos.XYZ;

        bool useLiftHi = FurnaceFxTuning.LiftFx.UseBlockHighlightsInsteadOfLiftParticles;
        List<BlockPos>? liftHiPos = useLiftHi ? new List<BlockPos>() : null;
        List<int>? liftHiColors = useLiftHi ? new List<int>() : null;

        foreach (string key in _effectAnchors)
        {
            if (!TryParseAnchorKey(key, out BlockPos anchor))
            {
                FurnaceParticleDiagnostics.Throttled(_capi, $"fx:parse:{key}", "skip: cannot parse anchor key token={0}", key);
                continue;
            }

            if (!TryResolveFacing(anchor, out _))
            {
                FurnaceParticleDiagnostics.Throttled(_capi, $"fx:facing:{key}", "skip: invalid furnace structure at anchor {0}", PostSteelLog.Pos(anchor));
                continue;
            }

            Vec3d hotAirPos = FurnaceLayout.LayerColumnCenterWorld(anchor, FurnaceLayout.LayerIndexHotAirY4);
            Vec3d chimney = FurnaceLayout.LayerColumnCenterWorld(anchor, FurnaceLayout.LayerIndexSmokeY8);
            int cullSq = FurnaceFxTuning.Culling.MaxEffectDistanceBlocks * FurnaceFxTuning.Culling.MaxEffectDistanceBlocks;
            if (chimney.SquareDistanceTo(playerPos) > cullSq)
            {
                FurnaceParticleDiagnostics.Throttled(
                    _capi,
                    $"fx:cull:{key}",
                    "skip: cull distance distSq={0} maxSq={1} chimney={2:F1},{3:F1},{4:F1} anchor={5}",
                    chimney.SquareDistanceTo(playerPos),
                    cullSq,
                    chimney.X,
                    chimney.Y,
                    chimney.Z,
                    key);
                continue;
            }

            bool clientBurning = FurnaceWorldProbe.IsBurningFuelInCrucibleColumn(world.BlockAccessor, anchor);
            bool serverBurning = lastSnapshotForMonitoredAnchor?.IsFuelBurning ?? false;
            bool burning = clientBurning || serverBurning;
            double temp = lastSnapshotForMonitoredAnchor?.TemperatureC ?? 0;

            if (!burning)
            {
                FurnaceParticleDiagnostics.Throttled(
                    _capi,
                    $"fx:nofuel:{key}",
                    "skip: fuel not burning clientBurn={0} serverBurn={1} tempC={2:F0}",
                    clientBurning,
                    serverBurning,
                    temp);
                continue;
            }

            BlockPos cellY4 = FurnaceLayout.LayerColumnBlock(anchor, FurnaceLayout.LayerIndexHotAirY4);
            BlockPos cellY8 = FurnaceLayout.LayerColumnBlock(anchor, FurnaceLayout.LayerIndexSmokeY8);
            FurnaceParticleDiagnostics.Throttled(
                _capi,
                $"fx:world:{key}",
                "burning FX: hotAir XYZ={0:F2},{1:F2},{2:F2} smoke XYZ={3:F2},{4:F2},{5:F2} | Y4={6} Y8={7} (rel ≈ F3 block coords)",
                hotAirPos.X,
                hotAirPos.Y,
                hotAirPos.Z,
                chimney.X,
                chimney.Y,
                chimney.Z,
                PostSteelLog.PosSpawnRelative(_capi, cellY4),
                PostSteelLog.PosSpawnRelative(_capi, cellY8));

            AgentLogSpawnVersusAbs(anchor, hotAirPos, chimney, playerPos);

            if (useLiftHi)
            {
                liftHiPos!.Add(cellY4.Copy());
                liftHiColors!.Add(FurnaceFxTuning.LiftFx.HotAirCellColor);
                liftHiPos.Add(cellY8.Copy());
                liftHiColors.Add(FurnaceFxTuning.LiftFx.SmokeCellColor);
            }
            else
            {
                EmitHotAirLift(hotAirPos, temp, player, key);

                int smMin = FurnaceFxTuning.SmokeLift.MinQtyWhenBurning;
                int smMax = FurnaceFxTuning.SmokeLift.MaxQtyWhenBurning;
                if (temp > FurnaceFxTuning.Temperature.HeavySmokeExtraCount)
                {
                    smMin += FurnaceFxTuning.SmokeLift.ExtraParticlesAboveHeavyTemp;
                    smMax += FurnaceFxTuning.SmokeLift.ExtraParticlesAboveHeavyTemp;
                }

                LiftParticleBurst smokeBurst = LiftParticleBurst.SmokeMvp(
                    smMin,
                    smMax,
                    FurnaceFxTuning.SmokeLift.BlocksUp,
                    FurnaceFxTuning.SmokeLift.RiseSpeed,
                    FurnaceParticlePalette.SmokeArgb(temp));
                FurnaceLiftParticleSystem.Emit(world, player, chimney, smokeBurst, _capi, key, "smoke");

                if (temp > FurnaceFxTuning.Temperature.Sparks)
                {
                    EmitSparks(chimney, temp, player, key);
                }
            }

            _soundAccum += dt;
            if (_soundAccum >= FurnaceFxTuning.EmberSound.IntervalSeconds)
            {
                _soundAccum = 0;
                world.PlaySoundAt(new AssetLocation("game:sounds/effect/ember"), chimney.X, chimney.Y, chimney.Z, player, false, 10f, 0.4f);
            }
        }

        if (useLiftHi)
        {
            if (liftHiPos!.Count > 0)
            {
                world.HighlightBlocks(player, FurnaceFxTuning.LiftFx.HighlightSlotId, liftHiPos, liftHiColors!);
            }
            else
            {
                ClearBurnLiftHighlights();
            }
        }
    }

    private void ClearBurnLiftHighlights()
    {
        if (!FurnaceFxTuning.LiftFx.UseBlockHighlightsInsteadOfLiftParticles)
        {
            return;
        }

        IPlayer? p = _capi.World.Player;
        if (p == null)
        {
            return;
        }

        _capi.World.HighlightBlocks(p, FurnaceFxTuning.LiftFx.HighlightSlotId, new List<BlockPos>());
    }

    private bool TryResolveFacing(BlockPos anchor, out BlockFacing structureFacing)
    {
        structureFacing = BlockFacing.SOUTH;
        StructureValidationResult r = _validator.Validate(_capi.World.BlockAccessor, anchor);
        if (!r.IsValid || r.Facing == null)
        {
            return false;
        }

        structureFacing = r.Facing;
        return true;
    }

    private void EmitHotAirLift(Vec3d pos, double tempC, IPlayer player, string anchorKey)
    {
        LiftParticleBurst burst = LiftParticleBurst.HotAirMvp(
            FurnaceFxTuning.HotAirLift.MinQtyWhenBurning,
            FurnaceFxTuning.HotAirLift.MaxQtyWhenBurning,
            FurnaceFxTuning.HotAirLift.BlocksUp,
            FurnaceFxTuning.HotAirLift.RiseSpeed,
            FurnaceParticlePalette.HotAirArgb(tempC));
        FurnaceLiftParticleSystem.Emit(_capi.World, player, pos, burst, _capi, anchorKey, "hotAir");
    }

    private void EmitSparks(Vec3d pos, double tempC, IPlayer player, string anchorKey)
    {
        if (_capi.World.Rand.NextDouble() > FurnaceFxTuning.Sparks.RngPassBase + tempC / FurnaceFxTuning.Sparks.RngPassTempDivisor)
        {
            FurnaceParticleDiagnostics.Throttled(_capi, $"sparks:rng:{anchorKey}", "skip sparks: RNG tempC={0:F0}", tempC);
            return;
        }

        int color = FurnaceParticlePalette.SparksArgb(tempC);
        Vec3d sparkMax = pos.AddCopy(0.2, 0.1, 0.2);
        SimpleParticleProperties sparks = new(
            1,
            2,
            color,
            pos,
            sparkMax,
            new Vec3f(-0.8f, 0.4f, -0.8f),
            new Vec3f(0.8f, 1.8f, 0.8f),
            0.35f,
            0.02f,
            0.1f,
            0.25f,
            EnumParticleModel.Cube);

        sparks.WithTerrainCollision = false;
        sparks.VertexFlags = 128;
        if (FurnaceFxTuning.ParticlesEngine.IgnoreUserParticleConfig)
        {
            sparks.IgnoreUserConfig = true;
        }

        IPlayer? sparkViewer = FurnaceFxTuning.ParticlesEngine.SpawnWithNullPlayer ? null : player;
        _capi.World.SpawnParticles(sparks, sparkViewer);

        FurnaceParticleDiagnostics.Throttled(
            _capi,
            $"emit:sparks:{anchorKey}",
            "sparks anchor={0} pos={1:F2},{2:F2},{3:F2} tempC={4:F0} color=0x{5:X8}",
            anchorKey,
            pos.X,
            pos.Y,
            pos.Z,
            tempC,
            color);
    }

    private static string AnchorKey(BlockPos p)
    {
        return $"{p.X}|{p.Y}|{p.Z}";
    }

    private static bool TryParseAnchorKey(string key, out BlockPos pos)
    {
        pos = new BlockPos(0, 0, 0);
        string[] parts = key.Split('|');
        if (parts.Length != 3)
        {
            return false;
        }

        if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
            || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)
            || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int z))
        {
            return false;
        }

        pos = new BlockPos(x, y, z);
        return true;
    }

    #region agent log

    private void AgentLogSpawnVersusAbs(BlockPos anchor, Vec3d hotAir, Vec3d chimney, Vec3d playerAbs)
    {
        long now = Environment.TickCount64;
        if (now - _lastAgentCoordLogMs < 3000)
        {
            return;
        }

        _lastAgentCoordLogMs = now;
        Vec3i rel = anchor.ToLocalPosition(_capi);
        try
        {
            string line = JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["sessionId"] = "877721",
                ["hypothesisId"] = "H1",
                ["location"] = "FurnaceBurnFxController.OnClientFxTick",
                ["message"] = "engine BlockPos vs spawn-relative (F3)",
                ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ["data"] = new Dictionary<string, object?>
                {
                    ["anchorAbs"] = $"{anchor.X},{anchor.Y},{anchor.Z}",
                    ["anchorSpawnRel"] = $"{rel.X},{rel.Y},{rel.Z}",
                    ["hotAirAbs"] = FormattableString.Invariant($"{hotAir.X:F3},{hotAir.Y:F3},{hotAir.Z:F3}"),
                    ["chimneyAbs"] = FormattableString.Invariant($"{chimney.X:F3},{chimney.Y:F3},{chimney.Z:F3}"),
                    ["playerAbs"] = FormattableString.Invariant($"{playerAbs.X:F3},{playerAbs.Y:F3},{playerAbs.Z:F3}")
                }
            });
            File.AppendAllText(AgentNdjsonPath, line + "\n");
        }
        catch
        {
        }
    }

    #endregion
}

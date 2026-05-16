using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Infrastructure;

/// <summary>
/// Параметры «как летит столб» на уровне движка. Высоту/скорость для печи см. <see cref="FurnaceFxTuning"/>.
/// <see cref="LiftParticleBurst.BlocksUp"/> / speed секунд — укладываются примерно в N блоков по Y.
/// </summary>
public static class FurnaceLiftParticleSystem
{
    private const float MinLifeSec = 0.15f;
    private const float MaxLifeSec = 20f;
    private const string AgentNdjsonPath = @"d:\Programs\VintageStory\Modding\vs-moding-workspace\debug-877721.log";
    private static readonly Dictionary<string, long> _visibilityLogAtMs = new();

    public static void Emit(
        IWorldAccessor world,
        IPlayer player,
        Vec3d origin,
        in LiftParticleBurst burst,
        ICoreClientAPI? particleDiagCapi,
        string? particleDiagAnchorKey,
        string? particleDiagKind)
    {
        float speed = Math.Max(burst.RiseSpeedBlocksPerSecond, 0.08f);
        float life = GameMath.Clamp(burst.BlocksUp / speed, MinLifeSec, MaxLifeSec);
        float h = burst.HorizontalVelocityJitter;
        float vyMin = burst.RiseSpeedBlocksPerSecond * (1f - burst.RiseSpeedVariance);
        float vyMax = burst.RiseSpeedBlocksPerSecond * (1f + burst.RiseSpeedVariance);
        double spread = burst.OriginSpread;
        var spreadVec = new Vec3d(spread, burst.OriginSpreadY, spread);
        Vec3d maxPos = origin.AddCopy(spreadVec.X, spreadVec.Y, spreadVec.Z);

        float scale = FurnaceFxTuning.ParticlesEngine.QuantityPerEmitScale;
        float qMin = Math.Max(0.5f, burst.MinCount * scale);
        float qMax = Math.Max(qMin + 0.01f, burst.MaxCount * scale);
        var minVel = new Vec3f(-h, vyMin, -h);
        var maxVel = new Vec3f(h, vyMax, h);

        IPlayer? particleViewer = FurnaceFxTuning.ParticlesEngine.SpawnWithNullPlayer ? null : player;

        if (FurnaceFxTuning.ParticlesEngine.UsePrimitiveFloatSpawn)
        {
            float qty = (qMin + qMax) * 0.5f;
            float pScale = (burst.MinSize + burst.MaxSize) * 0.5f;
            int colorSpawn = burst.ColorArgb;
            #region agent log
            AgentLogPreSpawnParticles(
                particleDiagKind,
                particleDiagAnchorKey,
                player,
                particleViewer,
                origin,
                maxPos,
                props: null,
                "primitiveFloat",
                qMin,
                qMax,
                qty,
                pScale,
                colorSpawn,
                in burst,
                life,
                world.BlockAccessor);
            #endregion

            world.SpawnParticles(
                qty,
                colorSpawn,
                origin,
                maxPos,
                minVel,
                maxVel,
                life,
                burst.GravityEffect,
                pScale,
                burst.Model,
                particleViewer);
        }
        else
        {
            SimpleParticleProperties p = new(
                qMin,
                qMax,
                burst.ColorArgb,
                origin,
                maxPos,
                minVel,
                maxVel,
                life,
                burst.GravityEffect,
                burst.MinSize,
                burst.MaxSize,
                burst.Model);

            p.WithTerrainCollision = burst.TerrainCollision;
            p.VertexFlags = burst.VertexFlags;
            p.Async = FurnaceFxTuning.ParticlesEngine.SpawnParticlesAsync;

            if (burst.DieInLiquid)
            {
                p.ShouldDieInLiquid = true;
            }

            if (FurnaceFxTuning.ParticlesEngine.IgnoreUserParticleConfig)
            {
                p.IgnoreUserConfig = true;
            }

            if (FurnaceFxTuning.ParticlesEngine.SetLightEmissionForLiftParticles)
            {
                p.LightEmission = ColorUtil.WhiteArgb;
            }

            #region agent log
            AgentLogPreSpawnParticles(
                particleDiagKind,
                particleDiagAnchorKey,
                player,
                particleViewer,
                origin,
                maxPos,
                p,
                "simpleParticle",
                qMin,
                qMax,
                primitiveQty: null,
                primitiveScale: null,
                primitiveColorPassedToEngine: null,
                in burst,
                life,
                world.BlockAccessor);
            #endregion

            world.SpawnParticles(p, particleViewer);
        }

        if (particleDiagCapi != null
            && particleDiagAnchorKey != null
            && particleDiagKind != null
            && FurnaceParticleDiagnostics.IsEnabled)
        {
            FurnaceParticleDiagnostics.Throttled(
                particleDiagCapi,
                $"emit:{particleDiagKind}:{particleDiagAnchorKey}",
                "lift kind={0} anchor={1} pos={2:F2},{3:F2},{4:F2} blocksUp={5} life={6:F2}s speed={7:F2} qty={8:F0}-{9:F0} (scale x{13}) model={10} color=0x{11:X8} playerNull={12} path={14}",
                particleDiagKind,
                particleDiagAnchorKey,
                origin.X,
                origin.Y,
                origin.Z,
                burst.BlocksUp,
                life,
                speed,
                qMin,
                qMax,
                burst.Model,
                burst.ColorArgb,
                particleViewer == null,
                FurnaceFxTuning.ParticlesEngine.QuantityPerEmitScale,
                FurnaceFxTuning.ParticlesEngine.UsePrimitiveFloatSpawn ? "primitiveFloat" : "simpleParticle");
        }
    }

    #region agent log

    private static void AgentLogPreSpawnParticles(
        string? kind,
        string? anchorKey,
        IPlayer? playerArg,
        IPlayer? viewerArg,
        Vec3d origin,
        Vec3d maxPos,
        SimpleParticleProperties? props,
        string spawnPath,
        float qMin,
        float qMax,
        float? primitiveQty,
        float? primitiveScale,
        int? primitiveColorPassedToEngine,
        in LiftParticleBurst burst,
        float life,
        IBlockAccessor blockAccessor)
    {
        if (kind == null || anchorKey == null)
        {
            return;
        }

        string dedup = $"{kind}|{anchorKey}";
        long now = Environment.TickCount64;
        if (_visibilityLogAtMs.TryGetValue(dedup, out long last) && now - last < 3000)
        {
            return;
        }

        _visibilityLogAtMs[dedup] = now;

        int bx = (int)Math.Floor(origin.X);
        int by = (int)Math.Floor(origin.Y);
        int bz = (int)Math.Floor(origin.Z);
        var bp = new BlockPos(bx, by, bz);
        Block solid = blockAccessor.GetBlock(bp, BlockLayersAccess.Solid);
        Block fluid = blockAccessor.GetBlock(bp, BlockLayersAccess.Fluid);
        bool fluidIsLiquidFlag = fluid.IsLiquid();
        double? distToPlayer = null;
        if (playerArg?.Entity != null)
        {
            distToPlayer = Math.Sqrt(origin.SquareDistanceTo(playerArg.Entity.Pos.XYZ));
        }

        try
        {
            string line = JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["sessionId"] = "877721",
                ["hypothesisId"] = "H29",
                ["runId"] = "light-emission-lift",
                ["location"] = "FurnaceLiftParticleSystem.Emit",
                ["message"] = "pre-SpawnParticles",
                ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ["data"] = new Dictionary<string, object?>
                {
                    ["kind"] = kind,
                    ["anchorKey"] = anchorKey,
                    ["spawnPath"] = spawnPath,
                    ["h29_lightEmissionSet"] = FurnaceFxTuning.ParticlesEngine.SetLightEmissionForLiftParticles,
                    ["h29_lightEmissionArgb"] = spawnPath == "simpleParticle" && FurnaceFxTuning.ParticlesEngine.SetLightEmissionForLiftParticles
                        ? ColorUtil.WhiteArgb
                        : (int?)null,
                    ["h27_ignoreUserConfig"] = props?.IgnoreUserConfig,
                    ["h27_ignoreUserTuning"] = FurnaceFxTuning.ParticlesEngine.IgnoreUserParticleConfig,
                    ["h13_async"] = props?.Async ?? false,
                    ["h14_primitiveQty"] = primitiveQty,
                    ["h14_primitiveScale"] = primitiveScale,
                    ["h12_qtyScale"] = FurnaceFxTuning.ParticlesEngine.QuantityPerEmitScale,
                    ["h12_qMin"] = qMin,
                    ["h12_qMax"] = qMax,
                    ["h12_minQty"] = props?.MinQuantity,
                    ["h12_addQty"] = props?.AddQuantity,
                    ["h2_viewerNull"] = viewerArg == null,
                    ["h2_ignoreUserConfig"] = props?.IgnoreUserConfig,
                    ["h3_dieInLiquid"] = props?.ShouldDieInLiquid ?? false,
                    ["h3_burstDieInLiquid"] = burst.DieInLiquid,
                    ["h4_solidCode"] = solid.Code?.ToShortString(),
                    ["h4_fluidCode"] = fluid.Code?.ToShortString(),
                    ["h4_fluidIsLiquid"] = fluidIsLiquidFlag,
                    ["h5_minPos"] = FormattableString.Invariant($"{origin.X:F4},{origin.Y:F4},{origin.Z:F4}"),
                    ["h5_maxPos"] = FormattableString.Invariant($"{maxPos.X:F4},{maxPos.Y:F4},{maxPos.Z:F4}"),
                    ["h5_life"] = life,
                    ["h5_minSize"] = burst.MinSize,
                    ["h5_maxSize"] = burst.MaxSize,
                    ["h5_model"] = burst.Model.ToString(),
                    ["h5_colorArgb"] = burst.ColorArgb,
                    ["h5_vertexFlags"] = burst.VertexFlags,
                    ["distToPlayerEntity"] = distToPlayer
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

public readonly struct LiftParticleBurst
{
    public int MinCount { get; init; }
    public int MaxCount { get; init; }
    public int ColorArgb { get; init; }
    /// <summary>Целевая высота подъёма по Y в блоках (приближённо, при малой гравитации).</summary>
    public int BlocksUp { get; init; }
    /// <summary>Средняя скорость вверх (блоки/с), порядок величины как у других модов на SimpleParticleProperties.</summary>
    public float RiseSpeedBlocksPerSecond { get; init; }
    public float RiseSpeedVariance { get; init; }
    public EnumParticleModel Model { get; init; }
    public float GravityEffect { get; init; }
    public float HorizontalVelocityJitter { get; init; }
    public double OriginSpread { get; init; }
    public double OriginSpreadY { get; init; }
    public float MinSize { get; init; }
    public float MaxSize { get; init; }
    public bool TerrainCollision { get; init; }
    public bool DieInLiquid { get; init; }
    public int VertexFlags { get; init; }

    public static LiftParticleBurst HotAirMvp(int minCount, int maxCount, int blocksUp, float riseSpeed, int colorArgb)
    {
        return new LiftParticleBurst
        {
            MinCount = minCount,
            MaxCount = maxCount,
            ColorArgb = colorArgb,
            BlocksUp = blocksUp,
            RiseSpeedBlocksPerSecond = riseSpeed,
            RiseSpeedVariance = 0.12f,
            Model = EnumParticleModel.Cube,
            GravityEffect = 0.012f,
            HorizontalVelocityJitter = 0.1f,
            OriginSpread = 0.2,
            OriginSpreadY = 0.12,
            MinSize = 0.09f,
            MaxSize = 0.2f,
            TerrainCollision = false,
            DieInLiquid = false,
            VertexFlags = 96
        };
    }

    public static LiftParticleBurst SmokeMvp(int minCount, int maxCount, int blocksUp, float riseSpeed, int colorArgb)
    {
        return new LiftParticleBurst
        {
            MinCount = minCount,
            MaxCount = maxCount,
            ColorArgb = colorArgb,
            BlocksUp = blocksUp,
            RiseSpeedBlocksPerSecond = riseSpeed,
            RiseSpeedVariance = 0.22f,
            Model = EnumParticleModel.Quad,
            GravityEffect = 0.03f,
            HorizontalVelocityJitter = 0.16f,
            OriginSpread = 0.35,
            OriginSpreadY = 0.2,
            MinSize = 0.35f,
            MaxSize = 0.65f,
            TerrainCollision = false,
            DieInLiquid = true,
            VertexFlags = 0
        };
    }
}


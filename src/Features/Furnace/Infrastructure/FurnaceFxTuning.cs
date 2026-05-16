using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Infrastructure;

/// <summary>
/// Единая точка числовых порогов и параметров подъёма частиц. Палитра — <see cref="FurnaceParticlePalette"/>.
/// Подмена FX подсветкой блоков: см. класс <see cref="LiftFx"/> и документ <c>docs/FURNACE_LIFT_FX_HIGHLIGHTS.md</c> (верифицированная механика координат/условий).
/// </summary>
public static class FurnaceFxTuning
{
    public static class Culling
    {
        public const int MaxEffectDistanceBlocks = 48;
    }

    public static class Temperature
    {
        public const double HeavySmokeExtraCount = 900;
        public const double Sparks = 650;
    }

    public static class HotAirLift
    {
        public const int BlocksUp = 4;
        public const float RiseSpeed = 1.15f;
        public const int MinQtyWhenBurning = 2;
        public const int MaxQtyWhenBurning = 4;
    }

    public static class SmokeLift
    {
        public const int BlocksUp = 6;
        public const float RiseSpeed = 0.55f;
        public const int MinQtyWhenBurning = 2;
        public const int MaxQtyWhenBurning = 3;
        public const int ExtraParticlesAboveHeavyTemp = 1;
    }

    public static class Sparks
    {
        public const double RngPassBase = 0.35;
        public const double RngPassTempDivisor = 4000;
    }

    public static class EmberSound
    {
        public const float IntervalSeconds = 2.6f;
    }

    public static class Diagnostics
    {
        /// <summary>
        /// Логи с префиксом [PostSteel] … в <c>client-debug.log</c> (уровень VerboseDebug), не в чат.
        /// Отключается при <see cref="PostSteelLog.VerboseEnabled"/> == false.
        /// </summary>
        public static bool ParticlesVerbose = true;

        /// <summary>Интервал между повторами одного и того же ключа диагностики (мс).</summary>
        public const int ParticleLogThrottleMs = 2500;
    }

    /// <summary>
    /// Подмена lift-FX подсветкой: <b>эталон</b> для координат и условий спавна (проверено в игре).
    /// Те же <see cref="FurnaceLayout"/>-ячейки Y4/Y8, что и для частиц; см. <c>docs/FURNACE_LIFT_FX_HIGHLIGHTS.md</c>.
    /// Не удалять ветку и не ломать слот <see cref="HighlightSlotId"/> без явной причины.
    /// </summary>
    public static class LiftFx
    {
        /// <summary>
        /// <c>true</c>: не спавнить горячий воздух/дым, а подсвечивать блоки Y4 (жар) и Y8 (дым).
        /// <c>false</c>: обычные частицы.
        /// </summary>
        public static readonly bool UseBlockHighlightsInsteadOfLiftParticles = true;

        /// <summary>Отдельный слот от <see cref="FurnaceProjectionController"/> (724901).</summary>
        public const int HighlightSlotId = 724902;

        public static readonly int HotAirCellColor = ColorUtil.ToRgba(200, 40, 40, 220);
        public static readonly int SmokeCellColor = ColorUtil.ToRgba(210, 14, 22, 40);
    }

    /// <summary>Вызов движка частиц: совпадение с ванильной кучей угля и обход лимитов графики.</summary>
    public static class ParticlesEngine
    {
        /// <summary><c>false</c>: передаём локального игрока в <c>SpawnParticles</c> (иначе на некоторых клиентах FX не видно).</summary>
        public const bool SpawnWithNullPlayer = false;

        /// <summary>Множитель min/max quantity за один вызов (ванильный пар ~50–100 за спавн; 2–4 визуально могут отсутствовать).</summary>
        public const float QuantityPerEmitScale = 10f;

        /// <summary><c>false</c>: синхронный спавн (async на клиенте может не попадать в рендер).</summary>
        public static readonly bool SpawnParticlesAsync = false;

        /// <summary><c>true</c>: использовать перегрузку <c>SpawnParticles(float qty, int color, …)</c> (без <c>IgnoreUserConfig</c> у движка). Для обхода лимита частиц клиента оставить <c>false</c>.</summary>
        public static readonly bool UsePrimitiveFloatSpawn = false;

        /// <summary>Не урезать модовые FX настройкой «качество частиц» / лимитами клиента.</summary>
        public const bool IgnoreUserParticleConfig = true;

        /// <summary><c>true</c>: выставить <see cref="SimpleParticleProperties.LightEmission"/> (см. комментарий к <c>IParticlePropertiesProvider.LightEmission</c> в vsapi).</summary>
        public static readonly bool SetLightEmissionForLiftParticles = true;
    }
}

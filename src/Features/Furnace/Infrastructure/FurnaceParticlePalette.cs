using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Infrastructure;

/// <summary>
/// Цвета FX от температуры и типа эффекта. Для частиц — <see cref="ColorUtil.ToRgba"/> (a,r,g,b),
/// т.к. <see cref="ColorUtil.ColorFromRgba(int, int, int, int)"/> пакует порядок байт иначе, чем ожидает рендер партиклов.
/// </summary>
public static class FurnaceParticlePalette
{
    public static int HotAirArgb(double temperatureC)
    {
        _ = temperatureC;
        return ColorUtil.ToRgba(250, 255, 80, 60);
    }

    public static int SmokeArgb(double temperatureC)
    {
        _ = temperatureC;
        return ColorUtil.ToRgba(220, 90, 90, 90);
    }

    public static int SparksArgb(double temperatureC)
    {
        _ = temperatureC;
        return ColorUtil.ToRgba(255, 255, 210, 120);
    }
}

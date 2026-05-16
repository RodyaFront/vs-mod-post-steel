using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PostSteel.Core.Logging;

public static class PostSteelLog
{
    private const string Prefix = "[PostSteel]";
    private static ICoreAPI? _api;

    // Keep verbose logs enabled during active development.
    public static bool VerboseEnabled { get; set; } = true;

    public static void Initialize(ICoreAPI api)
    {
        _api = api;
        Info("Logging initialized. Verbose={0}", VerboseEnabled);
    }

    public static void Info(string message, params object[] args)
    {
        if (_api == null)
        {
            return;
        }

        _api.Logger.Notification(Prefix + " " + string.Format(message, args));
    }

    public static void Debug(string message, params object[] args)
    {
        if (_api == null || !VerboseEnabled)
        {
            return;
        }

        _api.Logger.VerboseDebug(Prefix + " " + string.Format(message, args));
    }

    public static void Warn(string message, params object[] args)
    {
        if (_api == null)
        {
            return;
        }

        _api.Logger.Warning(Prefix + " " + string.Format(message, args));
    }

    public static string Pos(BlockPos? pos)
    {
        if (pos == null)
        {
            return "<null>";
        }

        return $"{pos.X},{pos.Y},{pos.Z}";
    }

    /// <summary>В F3 часто показывают координаты относительно точки спавна мира; <see cref="BlockPos.ToLocalPosition"/> совпадает с этим.</summary>
    public static string PosSpawnRelative(ICoreAPI api, BlockPos pos)
    {
        Vec3i r = pos.ToLocalPosition(api);
        return $"{pos.X},{pos.Y},{pos.Z} rel={r.X},{r.Y},{r.Z}";
    }
}

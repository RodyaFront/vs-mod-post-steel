using System.Collections.Generic;
using PostSteel.Core.Logging;
using Vintagestory.API.Client;

namespace PostSteel.Features.Furnace.Infrastructure;

internal static class FurnaceParticleDiagnostics
{
    private static readonly Dictionary<string, long> s_lastAtMs = new();

    public static bool IsEnabled =>
        FurnaceFxTuning.Diagnostics.ParticlesVerbose
        && PostSteelLog.VerboseEnabled;

    public static void Immediate(string message, params object[] args)
    {
        if (!IsEnabled)
        {
            return;
        }

        PostSteelLog.Debug("[particles] " + message, args);
    }

    public static void Throttled(ICoreClientAPI capi, string dedupeKey, string message, params object[] args)
    {
        if (!IsEnabled)
        {
            return;
        }

        long now = capi.ElapsedMilliseconds;
        int throttle = FurnaceFxTuning.Diagnostics.ParticleLogThrottleMs;
        if (s_lastAtMs.TryGetValue(dedupeKey, out long prev) && now - prev < throttle)
        {
            return;
        }

        s_lastAtMs[dedupeKey] = now;
        PostSteelLog.Debug("[particles] " + message, args);
    }
}

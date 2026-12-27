using AIZTG.Core.Models;

namespace AIZTG.Core.AI;

/// <summary>
/// Deterministic mapping from AccessContext (+ optional prev-fail count) to AnomalyFeatures.
/// Hash buckets are chosen to mirror the training-time buckets so inference is consistent.
/// </summary>
public static class FeatureExtractor
{
    private const int IpBuckets     = 32;
    private const int DeviceBuckets = 1000;

    // LoginDurationSec is intentionally NOT a feature: it's only known AFTER login,
    // not at the moment of the decision. Including it at inference time (as 0) would put
    // every login far from the training distribution and trigger false anomaly flags.
    public static AnomalyFeatures Build(AccessContext ctx, int prevFailCount24h)
        => new()
        {
            HourOfDay        = ctx.TimestampUtc.Hour,
            DayOfWeek        = (int)ctx.TimestampUtc.DayOfWeek,
            IpHashBucket     = HashStable(ctx.ClientIp)          % IpBuckets,
            DeviceIdNumeric  = HashStable(ctx.DeviceFingerprint) % DeviceBuckets,
            PrevFailCount24h = prevFailCount24h
        };

    // FNV-1a 32-bit — deterministic across runs, not .NET's randomized string hash.
    private static int HashStable(string s)
    {
        unchecked
        {
            var hash = (uint)2166136261;
            foreach (var c in s) { hash ^= c; hash *= 16777619; }
            return (int)(hash & 0x7FFFFFFF);
        }
    }
}

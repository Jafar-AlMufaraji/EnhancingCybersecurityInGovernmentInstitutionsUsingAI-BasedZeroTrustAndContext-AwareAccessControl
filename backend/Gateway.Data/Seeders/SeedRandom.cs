using AIZTG.Data.Entities;

namespace AIZTG.Data.Seeders;

internal sealed class SeedRandom
{
    private readonly Random _rng;

    public SeedRandom(Random rng) => _rng = rng;

    public Random Rng => _rng;

    public double Gaussian(double mean, double stdDev)
    {
        // Box-Muller transform.
        var u1 = 1.0 - _rng.NextDouble();
        var u2 = 1.0 - _rng.NextDouble();
        var z  = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        return mean + stdDev * z;
    }

    public static int ClampHour(int h) => h < 0 ? 0 : h > 23 ? 23 : h;

    public string RandomMac()
    {
        var bytes = new byte[6];
        _rng.NextBytes(bytes);
        return string.Join(':', bytes.Select(b => b.ToString("X2")));
    }

    public OsType RandomOs()
    {
        var r = _rng.NextDouble();
        return r < 0.6 ? OsType.Windows
             : r < 0.85 ? OsType.Linux
             : r < 0.98 ? OsType.MacOS
             : OsType.Other;
    }

    // Deterministic 32-hex-char id using _rng, not Guid.NewGuid() which bypasses the seed.
    public string Fingerprint()
        => $"{_rng.Next():x8}{_rng.Next():x8}{_rng.Next():x8}{_rng.Next():x8}";
}

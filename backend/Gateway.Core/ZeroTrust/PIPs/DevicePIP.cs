using AIZTG.Core.Models;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.ZeroTrust.PIPs;

public sealed class DevicePIP : IDevicePIP
{
    private readonly AppDbContext _db;

    public DevicePIP(AppDbContext db)
    {
        _db = db;
    }

    public async Task<double> EvaluateAsync(DeviceQuery input, CancellationToken ct = default)
    {
        var device = await _db.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DeviceFingerprint == input.Fingerprint, ct);

        if (device is null)
            return 20;

        if (!device.IsRegistered)
            return 30;

        var score = 50d;

        if (device.LastScanUtc is { } scan && scan >= DateTime.UtcNow.AddDays(-30))
            score += 25;

        if (device.OsType is OsType.Windows or OsType.Linux or OsType.MacOS)
            score += 15;

        return Math.Clamp(score, 0, 100);
    }
}

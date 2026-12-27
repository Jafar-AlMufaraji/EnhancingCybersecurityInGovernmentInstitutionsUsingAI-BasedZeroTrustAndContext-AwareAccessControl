using AIZTG.Data;
using AIZTG.Data.Entities;

namespace AIZTG.Core.Network;

public sealed class NetworkScanLogger
{
    private readonly AppDbContext _db;

    public NetworkScanLogger(AppDbContext db) => _db = db;

    public async Task LogAsync(
        ScanType scanType, string targetIp, string result,
        int? executedBy = null, CancellationToken ct = default)
    {
        _db.NetworkLogs.Add(new NetworkLog
        {
            ScanType             = scanType,
            TargetIp             = targetIp,
            Result               = result.Length > 500 ? result[..500] : result,
            ExecutedByEmployeeId = executedBy,
            TimestampUtc         = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }
}

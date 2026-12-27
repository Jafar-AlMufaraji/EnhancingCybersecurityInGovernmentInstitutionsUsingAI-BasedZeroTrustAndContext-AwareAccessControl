using AIZTG.Core.Models;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.Security;

public sealed class AuthService : IAuthService
{
    // Dummy hash forces BCrypt.Verify to run on unknown-user path → prevents username enumeration via timing.
    private static readonly string DummyHash =
        BCrypt.Net.BCrypt.HashPassword("prevent-timing-leak-placeholder");

    private readonly AppDbContext _db;

    public AuthService(AppDbContext db) => _db = db;

    public async Task<AuthResult> AuthenticateAsync(
        string username, string password, string clientIp, CancellationToken ct = default)
    {
        var emp = await _db.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Username == username, ct);

        var now = DateTime.UtcNow;

        if (emp is null)
        {
            _ = BCrypt.Net.BCrypt.Verify(password, DummyHash);
            await WriteLoginLogAsync(employeeId: 0, clientIp, success: false, now, ct);
            return new AuthResult(false, null, "Invalid credentials");
        }

        var ok = BCrypt.Net.BCrypt.Verify(password, emp.PasswordHash);
        await WriteLoginLogAsync(emp.Id, clientIp, ok, now, ct);

        return ok
            ? new AuthResult(true,  emp.Id, null)
            : new AuthResult(false, null,   "Invalid credentials");
    }

    private async Task WriteLoginLogAsync(
        int employeeId, string clientIp, bool success, DateTime now, CancellationToken ct)
    {
        // Skip the write on truly-unknown-user path — we have no FK target for employeeId=0.
        if (employeeId == 0) return;

        _db.LoginLogs.Add(new LoginLog
        {
            EmployeeId        = employeeId,
            HourOfDay         = now.Hour,
            DayOfWeek         = (int)now.DayOfWeek,
            ClientIp          = clientIp,
            DeviceFingerprint = string.Empty,
            LoginDurationSec  = 0,
            PrevFailCount24h  = 0,
            Success           = success,
            IsLabeledAnomaly  = false,
            TimestampUtc      = now
        });
        await _db.SaveChangesAsync(ct);
    }
}

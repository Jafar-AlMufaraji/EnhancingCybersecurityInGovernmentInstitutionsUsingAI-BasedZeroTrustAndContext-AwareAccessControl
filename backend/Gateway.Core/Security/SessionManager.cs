using AIZTG.Core.Models;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.Security;

public sealed class SessionManager : ISessionManager
{
    private static readonly TimeSpan IdleLifetime     = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(8);

    private readonly AppDbContext _db;

    public SessionManager(AppDbContext db) => _db = db;

    public async Task<SessionToken> CreateAsync(int employeeId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var row = new Session
        {
            Id                   = Guid.NewGuid(),
            EmployeeId           = employeeId,
            IssuedAtUtc          = now,
            IdleExpiresAtUtc     = now + IdleLifetime,
            AbsoluteExpiresAtUtc = now + AbsoluteLifetime,
            ClientIp             = string.Empty,
            DeviceFingerprint    = string.Empty
        };

        _db.Sessions.Add(row);
        await _db.SaveChangesAsync(ct);

        return new SessionToken(
            row.Id, row.EmployeeId, row.IssuedAtUtc,
            row.IdleExpiresAtUtc, row.AbsoluteExpiresAtUtc);
    }

    public async Task<bool> IsValidAsync(Guid sessionId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var row = await _db.Sessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId, ct);

        if (row is null || row.RevokedAtUtc is not null) return false;
        return row.IdleExpiresAtUtc > now && row.AbsoluteExpiresAtUtc > now;
    }

    public async Task RevokeAsync(Guid sessionId, CancellationToken ct = default)
    {
        var row = await _db.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (row is null) return;
        _db.Sessions.Remove(row);
        await _db.SaveChangesAsync(ct);
    }
}

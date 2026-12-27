using System.Security.Cryptography;
using System.Text;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.Security;

public sealed class OtpService : IOtpService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;

    public OtpService(AppDbContext db) => _db = db;

    public async Task<OtpIssueResult> IssueAsync(int employeeId, CancellationToken ct = default)
    {
        var code  = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var token = Guid.NewGuid().ToString("N");
        var now   = DateTime.UtcNow;

        _db.OtpChallenges.Add(new OtpChallenge
        {
            EmployeeId   = employeeId,
            CodeHash     = Hash(code),
            Token        = token,
            IssuedAtUtc  = now,
            ExpiresAtUtc = now + Lifetime
        });
        await _db.SaveChangesAsync(ct);

        return new OtpIssueResult(token, code);
    }

    public async Task<bool> VerifyAsync(int employeeId, string code, CancellationToken ct = default)
    {
        var now      = DateTime.UtcNow;
        var inputHash = Hash(code);

        var row = await _db.OtpChallenges
            .Where(c => c.EmployeeId == employeeId
                     && c.ConsumedAtUtc == null
                     && c.ExpiresAtUtc > now)
            .OrderByDescending(c => c.IssuedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (row is null) return false;
        if (!ConstantTimeEquals(row.CodeHash, inputHash)) return false;

        row.ConsumedAtUtc = now;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private static string Hash(string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
        return Convert.ToHexString(bytes);
    }

    private static bool ConstantTimeEquals(string a, string b)
    {
        if (a.Length != b.Length) return false;
        var result = 0;
        for (var i = 0; i < a.Length; i++) result |= a[i] ^ b[i];
        return result == 0;
    }
}

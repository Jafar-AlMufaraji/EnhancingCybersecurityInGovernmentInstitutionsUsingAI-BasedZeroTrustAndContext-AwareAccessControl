using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.ZeroTrust.PIPs;

public sealed class IdentityPIP : IIdentityPIP
{
    private readonly AppDbContext _db;

    public IdentityPIP(AppDbContext db)
    {
        _db = db;
    }

    public async Task<double> EvaluateAsync(int employeeId, CancellationToken ct = default)
    {
        var emp = await _db.Employees
            .AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Select(e => new { e.IsActive, e.Role, e.DepartmentId })
            .FirstOrDefaultAsync(ct);

        if (emp is null || !emp.IsActive)
            return 0;

        var score = 60d + emp.Role switch
        {
            EmployeeRole.Admin => 20,
            EmployeeRole.SecurityOfficer => 20,
            EmployeeRole.Manager => 15,
            EmployeeRole.Employee => 10,
            _ => 0
        };

        return Math.Clamp(score, 0, 100);
    }
}

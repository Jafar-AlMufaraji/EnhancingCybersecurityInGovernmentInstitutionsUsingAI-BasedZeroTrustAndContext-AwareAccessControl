using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.Security;

public sealed class UserAdminService : IUserAdminService
{
    private const int BcryptWorkFactor = 11;

    private readonly AppDbContext _db;

    public UserAdminService(AppDbContext db) => _db = db;

    public async Task<int> CreateAsync(CreateUserRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Username))
            throw new ArgumentException("Username is required", nameof(req));
        if (req.Password is null || req.Password.Length < 8)
            throw new ArgumentException("Password must be at least 8 characters", nameof(req));
        if (string.IsNullOrWhiteSpace(req.FullName))
            throw new ArgumentException("Full name is required", nameof(req));

        var exists = await _db.Employees.AnyAsync(e => e.Username == req.Username, ct);
        if (exists)
            throw new InvalidOperationException($"Username '{req.Username}' already exists");

        var employee = new Employee
        {
            Username       = req.Username.Trim(),
            PasswordHash   = BCrypt.Net.BCrypt.HashPassword(req.Password, BcryptWorkFactor),
            FullName       = req.FullName.Trim(),
            Role           = req.Role,
            ClearanceLevel = req.ClearanceLevel,
            DepartmentId   = req.DepartmentId,
            IsActive       = true,
            CreatedAtUtc   = DateTime.UtcNow
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);
        return employee.Id;
    }

    public async Task<bool> ResetPasswordAsync(int employeeId, string newPassword, CancellationToken ct = default)
    {
        if (newPassword is null || newPassword.Length < 8)
            throw new ArgumentException("Password must be at least 8 characters", nameof(newPassword));

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, ct);
        if (employee is null) return false;

        employee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, BcryptWorkFactor);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}

using AIZTG.Data.Entities;

namespace AIZTG.Core.Security;

public interface IUserAdminService
{
    /// <summary>
    /// Creates a new employee with a BCrypt-hashed password (work factor 11). Throws if the
    /// username already exists. The hash is computed inside this service so plaintext never
    /// crosses the UI boundary in a logged form.
    /// </summary>
    Task<int> CreateAsync(CreateUserRequest req, CancellationToken ct = default);

    /// <summary>
    /// Re-hashes the password for an existing employee. Returns false if the employee is missing.
    /// </summary>
    Task<bool> ResetPasswordAsync(int employeeId, string newPassword, CancellationToken ct = default);
}

public sealed record CreateUserRequest(
    string         Username,
    string         Password,
    string         FullName,
    EmployeeRole   Role,
    ClearanceLevel ClearanceLevel,
    int            DepartmentId);

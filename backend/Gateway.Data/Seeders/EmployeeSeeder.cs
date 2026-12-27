using AIZTG.Data.Entities;

namespace AIZTG.Data.Seeders;

internal sealed class EmployeeSeeder
{
    private static readonly string[] FirstNames =
    {
        "Ahmed", "Omar", "Ali", "Hussein", "Mohammed", "Youssef", "Karim", "Hassan",
        "Layla", "Zainab", "Noor", "Maryam", "Sara", "Aisha", "Fatima"
    };

    private static readonly string[] LastNames =
    {
        "Al-Iraqi", "Al-Baghdadi", "Al-Mosuli", "Al-Najafi",
        "Al-Basri", "Al-Karkhi", "Al-Adhami", "Al-Kadhimi"
    };

    private readonly SeedRandom _sr;

    public EmployeeSeeder(SeedRandom sr) => _sr = sr;

    public List<Employee> Build(List<Department> departments)
    {
        var list = new List<Employee>();
        var now  = DateTime.UtcNow;
        var id   = 1;

        foreach (var dept in departments)
        {
            // 10 per department: 1 Manager, 1 SecurityOfficer, 1 Admin, 7 Employees
            var roleMix = new[]
            {
                EmployeeRole.Manager,
                EmployeeRole.SecurityOfficer,
                EmployeeRole.Admin,
                EmployeeRole.Employee, EmployeeRole.Employee, EmployeeRole.Employee,
                EmployeeRole.Employee, EmployeeRole.Employee, EmployeeRole.Employee,
                EmployeeRole.Employee
            };

            foreach (var role in roleMix)
            {
                var rng      = _sr.Rng;
                var first    = FirstNames[rng.Next(FirstNames.Length)];
                var last     = LastNames[rng.Next(LastNames.Length)];
                var username = $"{first}.{last}.{id}".ToLowerInvariant().Replace("-", "");

                list.Add(new Employee
                {
                    Username       = username,
                    PasswordHash   = BCrypt.Net.BCrypt.HashPassword($"Seed@Emp{id}"),
                    FullName       = $"{first} {last}",
                    Role           = role,
                    ClearanceLevel = ClearanceForRole(role, dept.Code),
                    Department     = dept,
                    IsActive       = true,
                    CreatedAtUtc   = now.AddDays(-rng.Next(180, 1000))
                });
                id++;
            }
        }

        return list;
    }

    private static ClearanceLevel ClearanceForRole(EmployeeRole role, string deptCode) => role switch
    {
        EmployeeRole.Admin           => ClearanceLevel.TopSecret,
        EmployeeRole.SecurityOfficer => ClearanceLevel.TopSecret,
        EmployeeRole.Manager         => ClearanceLevel.Confidential,
        _                            => deptCode is "LEG" or "FIN"
                                           ? ClearanceLevel.Confidential
                                           : ClearanceLevel.Internal
    };
}

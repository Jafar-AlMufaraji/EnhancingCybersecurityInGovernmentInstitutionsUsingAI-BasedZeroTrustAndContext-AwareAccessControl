namespace AIZTG.Data.Entities;

public sealed class Employee
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public required string FullName { get; set; }
    public EmployeeRole Role { get; set; }
    public ClearanceLevel ClearanceLevel { get; set; }
    public int DepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }

    public Department Department { get; set; } = null!;
    public ICollection<Device> Devices { get; set; } = new List<Device>();
    public ICollection<Session> Sessions { get; set; } = new List<Session>();
    public ICollection<LoginLog> LoginLogs { get; set; } = new List<LoginLog>();
    public ICollection<AccessRequest> AccessRequests { get; set; } = new List<AccessRequest>();
}

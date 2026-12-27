namespace AIZTG.Data.Entities;

public sealed class Device
{
    public int Id { get; set; }
    public required string DeviceFingerprint { get; set; }
    public int? EmployeeId { get; set; }
    public required string MacAddress { get; set; }
    public OsType OsType { get; set; }
    public bool IsRegistered { get; set; } = true;
    public DateTime? LastScanUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Employee? Employee { get; set; }
}

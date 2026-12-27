namespace AIZTG.Data.Entities;

public sealed class Session
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int EmployeeId { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public DateTime IdleExpiresAtUtc { get; set; }
    public DateTime AbsoluteExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public required string ClientIp { get; set; }
    public required string DeviceFingerprint { get; set; }

    public Employee Employee { get; set; } = null!;
}

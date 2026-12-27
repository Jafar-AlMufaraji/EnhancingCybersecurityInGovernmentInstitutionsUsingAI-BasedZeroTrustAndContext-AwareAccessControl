namespace AIZTG.Data.Entities;

public sealed class AccessRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int EmployeeId { get; set; }
    public ResourceType ResourceType { get; set; }
    public int? ResourceId { get; set; }
    public required string ClientIp { get; set; }
    public required string DeviceFingerprint { get; set; }
    public AccessDecision Decision { get; set; }
    public double TrustScore { get; set; }
    public required string Reasoning { get; set; }
    public DateTime TimestampUtc { get; set; }

    public Employee Employee { get; set; } = null!;
    public TrustScoreRecord? TrustScoreRecord { get; set; }
}

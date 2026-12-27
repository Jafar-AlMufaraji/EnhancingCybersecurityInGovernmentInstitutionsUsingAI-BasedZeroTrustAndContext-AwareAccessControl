namespace AIZTG.Data.Entities;

public sealed class ThreatIp
{
    public int Id { get; set; }
    public required string IpAddress { get; set; }
    public Severity Severity { get; set; }
    public required string Source { get; set; }
    public DateTime AddedAtUtc { get; set; }
}

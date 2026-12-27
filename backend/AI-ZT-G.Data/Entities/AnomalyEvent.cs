namespace AIZTG.Data.Entities;

public sealed class AnomalyEvent
{
    public int Id { get; set; }
    public int? EmployeeId { get; set; }
    public AnomalyKind Kind { get; set; }
    public Severity Severity { get; set; }
    public required string Evidence { get; set; }
    public string? SourceIp { get; set; }
    public DateTime DetectedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }

    public Employee? Employee { get; set; }
}

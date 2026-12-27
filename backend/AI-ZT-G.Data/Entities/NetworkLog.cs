namespace AIZTG.Data.Entities;

public sealed class NetworkLog
{
    public long Id { get; set; }
    public required string TargetIp { get; set; }
    public ScanType ScanType { get; set; }
    public required string Result { get; set; }
    public int? ExecutedByEmployeeId { get; set; }
    public DateTime TimestampUtc { get; set; }

    public Employee? ExecutedByEmployee { get; set; }
}

namespace AIZTG.Data.Entities;

public sealed class LoginLog
{
    public long Id { get; set; }
    public int EmployeeId { get; set; }
    public int HourOfDay { get; set; }
    public int DayOfWeek { get; set; }
    public required string ClientIp { get; set; }
    public required string DeviceFingerprint { get; set; }
    public int LoginDurationSec { get; set; }
    public int PrevFailCount24h { get; set; }
    public bool Success { get; set; }
    public bool IsLabeledAnomaly { get; set; }
    public DateTime TimestampUtc { get; set; }

    public Employee Employee { get; set; } = null!;
}

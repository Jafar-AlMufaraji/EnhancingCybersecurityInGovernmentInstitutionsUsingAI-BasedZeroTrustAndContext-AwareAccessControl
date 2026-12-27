namespace AIZTG.Data.Entities;

public sealed class OtpChallenge
{
    public int      Id              { get; set; }
    public int      EmployeeId      { get; set; }
    public required string CodeHash { get; set; }          // SHA-256 hex, 64 chars
    public required string Token    { get; set; }          // opaque challenge token returned to UI
    public DateTime IssuedAtUtc     { get; set; }
    public DateTime ExpiresAtUtc    { get; set; }
    public DateTime? ConsumedAtUtc  { get; set; }

    public Employee Employee        { get; set; } = null!;
}

namespace AIZTG.Data.Entities;

public sealed class PolicyRule
{
    public int Id { get; set; }
    public required string Key { get; set; }
    public double Value { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

namespace AIZTG.Data.Entities;

public sealed class TrustScoreRecord
{
    public int Id { get; set; }
    public Guid AccessRequestId { get; set; }
    public double IdentityScore { get; set; }
    public double DeviceScore { get; set; }
    public double LocationScore { get; set; }
    public double TimeScore { get; set; }
    public double BehaviorScore { get; set; }
    public double? BehaviorRuleScore { get; set; }
    public double? BehaviorMlScore   { get; set; }
    public double RiskPenalty { get; set; }
    public double FinalScore { get; set; }
    public DateTime ComputedAtUtc { get; set; }

    public AccessRequest AccessRequest { get; set; } = null!;
}

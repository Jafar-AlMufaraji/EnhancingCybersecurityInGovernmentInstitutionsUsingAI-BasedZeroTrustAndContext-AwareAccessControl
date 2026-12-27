namespace AIZTG.Core.TrustScore;

/// <summary>
/// Weights + thresholds + penalty scale. Loaded once from the PolicyRules table by
/// PolicyWeightsLoader and cached for the app lifetime — values are not runtime-mutable in the PoC.
/// </summary>
public sealed record PolicyWeights
{
    public double Identity            { get; init; } = 0.20;
    public double Device              { get; init; } = 0.20;
    public double Location            { get; init; } = 0.20;
    public double Time                { get; init; } = 0.15;
    public double Behavior            { get; init; } = 0.25;

    public double AllowThreshold      { get; init; } = 80.0;
    public double MfaThreshold        { get; init; } = 50.0;

    public double PenaltyThreatLow    { get; init; } = 10.0;
    public double PenaltyThreatMedium { get; init; } = 30.0;
    public double PenaltyThreatHigh   { get; init; } = 50.0;

    public double MlBlendRules        { get; init; } = 0.6;
    public double MlBlendModel        { get; init; } = 0.4;
}

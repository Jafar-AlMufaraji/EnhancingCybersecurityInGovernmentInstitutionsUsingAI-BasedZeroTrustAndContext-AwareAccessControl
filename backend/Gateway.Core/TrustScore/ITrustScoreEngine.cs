using AIZTG.Core.Models;

namespace AIZTG.Core.TrustScore;

public interface ITrustScoreEngine
{
    /// <summary>
    /// يطبّق المعادلة المرجّحة على الدرجات الخمس ويطرح عقوبة التهديد ويعيد التفصيل الكامل.
    /// Applies the weighted formula to the five context scores using <paramref name="behavior"/>.Blended,
    /// subtracts <paramref name="riskPenalty"/>, clamps to [0,100], and maps to an AccessDecisionKind.
    /// The returned breakdown carries both the blended Behavior value and the underlying rule/ML split.
    /// </summary>
    TrustScoreBreakdown Compute(
        double identity,
        double device,
        double location,
        double time,
        BehaviorBreakdown behavior,
        double riskPenalty);

    AccessDecisionKind MapKind(double finalScore);

    PolicyWeights Weights { get; }
}

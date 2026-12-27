using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// Scores behavior as a rule / ML split. Phase 2 rules path: base 70 ± prev-fail penalty ± modal-hour bonus.
/// Phase 3 ML path: RandomizedPCA anomaly score mapped to [0,100] and blended per PolicyRules.ml.blend.*.
/// When the detector is not loaded, <see cref="BehaviorBreakdown.MlScore"/> is NaN and
/// <see cref="BehaviorBreakdown.Blended"/> equals <see cref="BehaviorBreakdown.RuleScore"/>.
/// </summary>
public interface IBehaviorPIP : IPolicyInformationPoint<BehaviorQuery, BehaviorBreakdown> { }

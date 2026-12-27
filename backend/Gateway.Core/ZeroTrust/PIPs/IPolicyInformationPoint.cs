namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// Generic base for every PIP. A PIP takes a typed input and returns a typed output.
/// Does not enforce async — most concrete PIPs are DB-backed and will be async,
/// but pure computations (e.g. time-of-day) can be sync.
/// </summary>
public interface IPolicyInformationPoint<in TInput, TOutput>
{
    Task<TOutput> EvaluateAsync(TInput input, CancellationToken ct = default);
}

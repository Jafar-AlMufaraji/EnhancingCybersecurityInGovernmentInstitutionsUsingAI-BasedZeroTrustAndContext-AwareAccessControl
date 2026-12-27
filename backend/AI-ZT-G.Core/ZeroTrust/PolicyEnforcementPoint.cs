using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust;

public sealed class PolicyEnforcementPoint : IPolicyEnforcementPoint
{
    private readonly IPolicyEngine        _pe;
    private readonly IPolicyAdministrator _pa;

    public PolicyEnforcementPoint(IPolicyEngine pe, IPolicyAdministrator pa)
    {
        _pe = pe;
        _pa = pa;
    }

    public async Task<PolicyEnforcementResult> EvaluateAsync(
        AccessContext ctx, CancellationToken ct = default)
    {
        var decision = await _pe.DecideAsync(ctx, ct);
        return await _pa.EnforceAsync(decision, ctx, ct);
    }
}

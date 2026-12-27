using AIZTG.Core.Models;
using AIZTG.Core.TrustScore;
using AIZTG.Core.ZeroTrust.PIPs;
using AIZTG.Data;
using AIZTG.Data.Entities;

namespace AIZTG.Core.ZeroTrust;

public sealed class PolicyEngine : IPolicyEngine
{
    private readonly ITrustScoreEngine _engine;
    private readonly IIdentityPIP      _identity;
    private readonly IDevicePIP        _device;
    private readonly ILocationPIP      _location;
    private readonly IBehaviorPIP      _behavior;
    private readonly IThreatIntelPIP   _threat;
    private readonly AppDbContext      _db;

    public PolicyEngine(
        ITrustScoreEngine engine,
        IIdentityPIP identity, IDevicePIP device, ILocationPIP location,
        IBehaviorPIP behavior, IThreatIntelPIP threat,
        AppDbContext db)
    {
        _engine   = engine;
        _identity = identity; _device = device; _location = location;
        _behavior = behavior; _threat = threat;
        _db       = db;
    }

    public async Task<PolicyDecision> DecideAsync(AccessContext ctx, CancellationToken ct = default)
    {
        var threat = await _threat.EvaluateAsync(ctx.ClientIp, ct);

        if (threat.Level == Severity.Critical)
        {
            var bypass = new TrustScoreBreakdown(
                Identity: 0, Device: 0, Location: 0, Time: 0, Behavior: 0,
                RiskPenalty: 0, Final: 0,
                Reasoning:    $"Critical threat IP {ctx.ClientIp} — bypassed formula",
                BehaviorRule: 0,
                BehaviorMl:   double.NaN);
            var request = await PersistAsync(ctx, bypass, AccessDecisionKind.Deny, ct);
            return new PolicyDecision(AccessDecisionKind.Deny, bypass,
                DenyReason: bypass.Reasoning, RequestId: request.Id);
        }

        var identity = await _identity.EvaluateAsync(ctx.EmployeeId, ct);
        var device   = await _device.EvaluateAsync(new DeviceQuery(ctx.DeviceFingerprint, ctx.DeviceId), ct);
        var location = await _location.EvaluateAsync(ctx.ClientIp, ct);
        var time     = EvaluateTime(ctx.TimestampUtc);
        var behavior = await _behavior.EvaluateAsync(new BehaviorQuery(ctx.EmployeeId, ctx), ct);

        var breakdown = _engine.Compute(identity, device, location, time, behavior, threat.Penalty);
        var kind      = _engine.MapKind(breakdown.Final);

        var persisted = await PersistAsync(ctx, breakdown, kind, ct);

        var denyReason = kind == AccessDecisionKind.Deny ? breakdown.Reasoning : null;
        return new PolicyDecision(kind, breakdown, denyReason, persisted.Id);
    }

    private static double EvaluateTime(DateTime utc)
    {
        var hour      = utc.Hour;
        var dayOfWeek = (int)utc.DayOfWeek;   // 0=Sun,1=Mon,...,5=Fri,6=Sat
        var isWeekend = dayOfWeek == 5 || dayOfWeek == 6;

        if (hour is >= 22 or < 6) return 10;     // deep off-hours
        if (isWeekend)            return 40;     // weekend daytime
        if (hour is >= 8 and <= 16) return 90;   // nominal working hours Sun–Thu
        return 60;                                // off-hours weekday
    }

    private async Task<AccessRequest> PersistAsync(
        AccessContext ctx, TrustScoreBreakdown b, AccessDecisionKind kind, CancellationToken ct)
    {
        var request = new AccessRequest
        {
            Id                = Guid.NewGuid(),
            EmployeeId        = ctx.EmployeeId,
            ResourceType      = ctx.ResourceType,
            ResourceId        = ctx.ResourceId,
            ClientIp          = ctx.ClientIp,
            DeviceFingerprint = ctx.DeviceFingerprint,
            Decision          = MapToDbEnum(kind),
            TrustScore        = b.Final,
            Reasoning         = b.Reasoning,
            TimestampUtc      = ctx.TimestampUtc
        };
        _db.AccessRequests.Add(request);

        _db.TrustScoreRecords.Add(new TrustScoreRecord
        {
            AccessRequestId   = request.Id,
            IdentityScore     = b.Identity,
            DeviceScore       = b.Device,
            LocationScore     = b.Location,
            TimeScore         = b.Time,
            BehaviorScore     = b.Behavior,
            BehaviorRuleScore = NaNtoNull(b.BehaviorRule),
            BehaviorMlScore   = NaNtoNull(b.BehaviorMl),
            RiskPenalty       = b.RiskPenalty,
            FinalScore        = b.Final,
            ComputedAtUtc     = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return request;
    }

    private static double? NaNtoNull(double v) => double.IsNaN(v) ? (double?)null : v;

    private static AccessDecision MapToDbEnum(AccessDecisionKind kind) => kind switch
    {
        AccessDecisionKind.Allow => AccessDecision.Allow,
        AccessDecisionKind.Mfa   => AccessDecision.Mfa,
        AccessDecisionKind.Deny  => AccessDecision.Deny,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown decision kind")
    };
}

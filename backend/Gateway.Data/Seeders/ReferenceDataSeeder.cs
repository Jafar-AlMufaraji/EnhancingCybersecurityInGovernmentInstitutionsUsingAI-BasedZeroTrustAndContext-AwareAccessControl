using AIZTG.Data.Entities;

namespace AIZTG.Data.Seeders;

internal sealed class ReferenceDataSeeder
{
    private readonly SeedRandom _sr;

    public ReferenceDataSeeder(SeedRandom sr) => _sr = sr;

    public static List<Department> BuildDepartments() => new()
    {
        new() { Name = "Human Resources",  Code = "HR"   },
        new() { Name = "Finance",          Code = "FIN"  },
        new() { Name = "Information Tech", Code = "IT"   },
        new() { Name = "Legal",            Code = "LEG"  },
        new() { Name = "Administration",   Code = "ADM"  }
    };

    public static List<PolicyRule> BuildPolicyRules()
    {
        var now = DateTime.UtcNow;
        return new List<PolicyRule>
        {
            new() { Key = "weight.identity",       Value = 0.20, UpdatedAtUtc = now },
            new() { Key = "weight.device",         Value = 0.20, UpdatedAtUtc = now },
            new() { Key = "weight.location",       Value = 0.20, UpdatedAtUtc = now },
            new() { Key = "weight.time",           Value = 0.15, UpdatedAtUtc = now },
            new() { Key = "weight.behavior",       Value = 0.25, UpdatedAtUtc = now },
            new() { Key = "threshold.allow",       Value = 80,   UpdatedAtUtc = now },
            new() { Key = "threshold.mfa",         Value = 50,   UpdatedAtUtc = now },
            new() { Key = "penalty.threat.low",    Value = 10,   UpdatedAtUtc = now },
            new() { Key = "penalty.threat.medium", Value = 30,   UpdatedAtUtc = now },
            new() { Key = "penalty.threat.high",   Value = 50,   UpdatedAtUtc = now },
            new() { Key = "ml.blend.rules",        Value = 0.6,  UpdatedAtUtc = now },
            new() { Key = "ml.blend.model",        Value = 0.4,  UpdatedAtUtc = now }
        };
    }

    public List<ThreatIp> BuildThreatIps()
    {
        var now  = DateTime.UtcNow;
        var rng  = _sr.Rng;
        var list = new List<ThreatIp>();
        var plan = new (int count, Severity sev)[]
        {
            (2, Severity.Critical),
            (5, Severity.High),
            (8, Severity.Medium),
            (5, Severity.Low)
        };

        var i = 0;
        foreach (var (count, sev) in plan)
        {
            for (var n = 0; n < count; n++)
            {
                list.Add(new ThreatIp
                {
                    IpAddress  = $"203.0.113.{++i}",
                    Severity   = sev,
                    Source     = "seed",
                    AddedAtUtc = now.AddDays(-rng.Next(1, 180))
                });
            }
        }

        return list;
    }
}

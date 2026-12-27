using AIZTG.Data.Entities;

namespace AIZTG.Data.Seeders;

internal sealed class LoginLogSeeder
{
    // 3000 rows total; ~15% labeled anomalous.
    private const int    Total              = 3000;
    private const double AnomalyRatio       = 0.15;

    // ~5% of "normal" logs legitimately occur on weekends (security officers on call,
    // late-shift admins). Without this, DayOfWeek becomes a perfect leak feature and
    // ML would trivially classify on weekend alone.
    private const double NormalWeekendRatio = 0.05;

    private static readonly string[] NormalIps =
    {
        "10.0.0.1", "10.0.0.2", "10.0.0.3", "10.0.0.4", "10.0.0.5",
        "192.168.1.1", "192.168.1.2", "192.168.1.3", "192.168.1.4", "192.168.1.5"
    };

    private readonly SeedRandom _sr;

    public LoginLogSeeder(SeedRandom sr) => _sr = sr;

    public List<LoginLog> Build(List<Employee> employees, List<Device> devices, List<ThreatIp> threatIps)
    {
        var rng          = _sr.Rng;
        var threatIpPool = threatIps.Select(t => t.IpAddress).ToArray();
        var ownedDevices = devices.Where(d => d.EmployeeId.HasValue)
                                  .GroupBy(d => d.EmployeeId!.Value)
                                  .ToDictionary(g => g.Key, g => g.First().DeviceFingerprint);

        var logs     = new List<LoginLog>(Total);
        var baseTime = DateTime.UtcNow.AddDays(-30);

        for (var i = 0; i < Total; i++)
        {
            var emp       = employees[rng.Next(employees.Count)];
            var isAnomaly = rng.NextDouble() < AnomalyRatio;

            var row = isAnomaly
                ? BuildAnomalous(emp, threatIpPool, rng)
                : BuildNormal(emp, ownedDevices, rng);

            var dayOffset = baseTime.AddDays(rng.Next(0, 30));
            var timestamp = new DateTime(
                dayOffset.Year, dayOffset.Month, dayOffset.Day,
                row.hour, rng.Next(0, 60), rng.Next(0, 60),
                DateTimeKind.Utc);

            logs.Add(new LoginLog
            {
                EmployeeId        = emp.Id,
                HourOfDay         = row.hour,
                DayOfWeek         = row.day,
                ClientIp          = row.ip,
                DeviceFingerprint = row.fp,
                LoginDurationSec  = row.durationSec,
                PrevFailCount24h  = row.prevFails,
                Success           = row.success,
                IsLabeledAnomaly  = isAnomaly,
                TimestampUtc      = timestamp
            });
        }

        return logs;
    }

    private (int hour, int day, string ip, string fp, int durationSec, int prevFails, bool success)
        BuildAnomalous(Employee _, string[] threatIpPool, Random rng)
    {
        var hour        = rng.Next(0, 6);                     // 00:00-05:59
        var day         = rng.Next(7);                        // any day incl. weekend
        var ip          = rng.NextDouble() < 0.5
                             ? threatIpPool[rng.Next(threatIpPool.Length)]
                             : $"198.51.100.{rng.Next(1, 255)}";
        var fp          = $"unknown-{rng.Next(100000, 999999)}";
        var durationSec = rng.NextDouble() < 0.5 ? rng.Next(1, 10) : rng.Next(10800, 28800);
        var prevFails   = rng.Next(3, 12);
        var success     = rng.NextDouble() < 0.3;
        return (hour, day, ip, fp, durationSec, prevFails, success);
    }

    private (int hour, int day, string ip, string fp, int durationSec, int prevFails, bool success)
        BuildNormal(Employee emp, Dictionary<int, string> ownedDevices, Random rng)
    {
        var hour        = SeedRandom.ClampHour((int)Math.Round(_sr.Gaussian(9.0, 1.5)));
        var day         = rng.NextDouble() < NormalWeekendRatio
                             ? rng.Next(5, 7)                 // 5=Sat, 6=Sun (on-call / late shift)
                             : rng.Next(0, 5);                // Sun–Thu work week
        var ip          = NormalIps[rng.Next(NormalIps.Length)];
        var fp          = ownedDevices.TryGetValue(emp.Id, out var f) ? f : NormalIps[0];
        var durationSec = Math.Max(60, (int)Math.Round(_sr.Gaussian(2700, 900)));
        var prevFails   = rng.NextDouble() < 0.05 ? 1 : 0;
        return (hour, day, ip, fp, durationSec, prevFails, success: true);
    }
}

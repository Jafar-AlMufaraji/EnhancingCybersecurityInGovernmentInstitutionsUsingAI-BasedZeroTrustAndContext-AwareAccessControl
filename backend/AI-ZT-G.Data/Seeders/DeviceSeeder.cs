using AIZTG.Data.Entities;

namespace AIZTG.Data.Seeders;

internal sealed class DeviceSeeder
{
    private const int SharedDeviceCount = 30;

    private readonly SeedRandom _sr;

    public DeviceSeeder(SeedRandom sr) => _sr = sr;

    public List<Device> Build(List<Employee> employees)
    {
        var list = new List<Device>();
        var now  = DateTime.UtcNow;
        var rng  = _sr.Rng;

        foreach (var emp in employees)
        {
            list.Add(new Device
            {
                DeviceFingerprint = _sr.Fingerprint(),
                EmployeeId        = emp.Id,
                MacAddress        = _sr.RandomMac(),
                OsType            = _sr.RandomOs(),
                IsRegistered      = true,
                LastScanUtc       = now.AddDays(-rng.Next(1, 45)),
                CreatedAtUtc      = now.AddDays(-rng.Next(90, 365))
            });
        }

        for (var i = 0; i < SharedDeviceCount; i++)
        {
            list.Add(new Device
            {
                DeviceFingerprint = _sr.Fingerprint(),
                EmployeeId        = null,
                MacAddress        = _sr.RandomMac(),
                OsType            = OsType.Windows,
                IsRegistered      = true,
                LastScanUtc       = now.AddDays(-rng.Next(1, 90)),
                CreatedAtUtc      = now.AddDays(-rng.Next(200, 800))
            });
        }

        return list;
    }
}

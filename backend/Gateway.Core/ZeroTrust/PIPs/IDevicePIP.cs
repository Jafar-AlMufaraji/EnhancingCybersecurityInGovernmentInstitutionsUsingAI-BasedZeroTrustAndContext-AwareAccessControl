using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// Scores a device from its fingerprint and optional device id.
/// Unknown = 20, Known + unregistered = 30, Known + registered base 50, +25 if recently scanned, +15 for known OS.
/// </summary>
public interface IDevicePIP : IPolicyInformationPoint<DeviceQuery, double> { }

using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace AI_ZT_G.UI.Infrastructure;

public static class DeviceFingerprint
{
    public static string Current()
    {
        var seed  = $"{Environment.MachineName}|{Environment.OSVersion}|{PrimaryMac()}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string PrimaryMac()
    {
        var nic = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(n => n.OperationalStatus == OperationalStatus.Up
                              && n.NetworkInterfaceType != NetworkInterfaceType.Loopback);
        return nic?.GetPhysicalAddress().ToString() ?? "unknown";
    }
}

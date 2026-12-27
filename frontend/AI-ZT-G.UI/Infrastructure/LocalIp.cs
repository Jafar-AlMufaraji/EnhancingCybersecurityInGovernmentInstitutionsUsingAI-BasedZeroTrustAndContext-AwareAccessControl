using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace AI_ZT_G.UI.Infrastructure;

public static class LocalIp
{
    public static string Get()
    {
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            foreach (var ip in ni.GetIPProperties().UnicastAddresses)
            {
                if (ip.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(ip.Address))
                    return ip.Address.ToString();
            }
        }
        return "127.0.0.1";
    }
}

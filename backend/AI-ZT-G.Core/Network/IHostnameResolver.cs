namespace AIZTG.Core.Network;

public interface IHostnameResolver
{
    /// <summary>
    /// يحلّ الاسم إلى IP (أو العكس) باستخدام Dns.GetHostEntryAsync. يسجّل كل استعلام في NetworkLogs.
    /// </summary>
    Task<HostnameResult> ResolveAsync(string hostOrIp, CancellationToken ct = default);
}

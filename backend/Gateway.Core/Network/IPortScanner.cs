namespace AIZTG.Core.Network;

public interface IPortScanner
{
    /// <summary>
    /// يفحص كل منفذ عبر TcpClient.ConnectAsync مع مهلة 1000ms. يُرجع النتائج بصيغة async stream،
    /// ويسجّل ملخّصاً واحداً (كل المنافذ المفتوحة) في NetworkLogs.
    /// </summary>
    IAsyncEnumerable<PortResult> ScanAsync(
        string host,
        IEnumerable<int> ports,
        int timeoutMs = 1000,
        CancellationToken ct = default);
}

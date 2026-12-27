using AIZTG.Data.Entities;

namespace AIZTG.Core.Security;

/// <summary>
/// SIMULATED for PoC — a real document-management pipeline would also version the file,
/// store bytes (encrypted) in a blob store, and publish DLP events. In the PoC we scan bytes
/// in memory, write a Document row on Clean, and an AnomalyEvent row otherwise.
/// </summary>
public interface IDocumentUploadService
{
    Task<UploadResult> RegisterAsync(
        int employeeId, string fileName, ClearanceLevel sensitivity,
        ScanVerdict verdict, CancellationToken ct = default);
}

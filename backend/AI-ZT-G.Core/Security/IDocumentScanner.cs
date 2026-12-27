namespace AIZTG.Core.Security;

/// <summary>
/// SIMULATED for PoC — production would integrate an on-host AV engine (ClamAV daemon,
/// Windows Defender AM API) or a managed content-inspection gateway. This scanner is a
/// deliberately simple heuristic: magic-byte check, extension↔content match, string patterns,
/// and threat-registry cross-check. It is NOT an antivirus — it blocks the obvious and flags
/// the plausibly-bad, nothing more. Replacement path: swap the implementation behind this
/// interface; the UI streaming contract stays the same.
/// </summary>
public interface IDocumentScanner
{
    /// <summary>
    /// Yields each scan stage as it completes so the UI can render a live checklist.
    /// Caller should materialise to a list and pass it to <see cref="Aggregate"/>.
    /// </summary>
    IAsyncEnumerable<ScanStep> ScanStreamAsync(
        byte[] content, string fileName, CancellationToken ct = default);

    /// <summary>Collapses the yielded steps into a single verdict.</summary>
    ScanVerdict Aggregate(IReadOnlyList<ScanStep> steps);
}

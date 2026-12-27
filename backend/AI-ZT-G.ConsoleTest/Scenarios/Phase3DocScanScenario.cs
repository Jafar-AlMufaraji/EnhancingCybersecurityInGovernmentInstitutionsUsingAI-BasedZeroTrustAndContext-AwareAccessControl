using System.Text;
using AIZTG.Core.Security;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase3DocScanScenario
{
    private readonly IDocumentScanner _scanner;

    public Phase3DocScanScenario(IDocumentScanner scanner) => _scanner = scanner;

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        // Each buffer must be ≥ 64 B (scanner minimum) so "File loaded" doesn't trip Suspicious.
        var padding = new string('.', 96);
        var buffers = new (string name, byte[] bytes, ScanLevel expected)[]
        {
            ("plain.txt",  Encoding.UTF8.GetBytes($"hello world — just a clean note {padding}"), ScanLevel.Clean),
            ("fake.pdf",   MakeFakePdfWithMzHeader(padding),                                     ScanLevel.Malicious),
            ("payload.js", Encoding.UTF8.GetBytes($"var x = eval(\"FromBase64String('...')\"); {padding}"), ScanLevel.Suspicious)
        };

        var allPass = true;
        foreach (var (name, bytes, expected) in buffers)
        {
            ScenarioTrace.Ml($"--- Scanning '{name}' ({bytes.Length} B) · expected={expected} ---");
            var steps = new List<ScanStep>();
            await foreach (var step in _scanner.ScanStreamAsync(bytes, name, ct))
            {
                steps.Add(step);
                ScenarioTrace.Ml($"  [{step.Status,-10}] {step.Label,-28} {step.Detail}");
            }
            var verdict = _scanner.Aggregate(steps);
            ScenarioTrace.Ml($"  → verdict: {verdict.Level}  findings={verdict.Findings.Count}");
            var pass = verdict.Level == expected;
            ScenarioTrace.Assert(pass, $"{name}: got {verdict.Level}, expected {expected}");
            allPass &= pass;
        }
        return allPass ? 0 : 1;
    }

    private static byte[] MakeFakePdfWithMzHeader(string padding)
    {
        // PE header masquerading as a PDF — the scanner must block on magic-byte step.
        var prefix = new byte[] { (byte)'M', (byte)'Z', 0x90, 0x00 };
        var rest   = Encoding.UTF8.GetBytes($" appears to be a PDF but isn't {padding}");
        return prefix.Concat(rest).ToArray();
    }
}

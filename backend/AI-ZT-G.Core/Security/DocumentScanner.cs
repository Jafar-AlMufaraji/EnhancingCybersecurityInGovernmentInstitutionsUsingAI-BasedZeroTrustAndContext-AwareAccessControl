using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using AIZTG.Data;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace AIZTG.Core.Security;

/// <summary>
/// SIMULATED for PoC — basic heuristic content scanner (not an antivirus).
/// Emits 6 stages via IAsyncEnumerable so the UI can render a live checklist.
/// Honesty: this catches the obvious (PE masquerading as PDF, threat-IP-bearing content) and
/// misses anything sophisticated. Production-grade AV replaces the implementation behind
/// IDocumentScanner; the streaming contract stays stable.
/// </summary>
public sealed class DocumentScanner : IDocumentScanner
{
    private const int StepDelayMs = 120;   // visible cadence for the UI without feeling slow.
    private const int MinBytes    = 64;
    private const int MaxBytes    = 50 * 1024 * 1024;

    private static readonly string[] Patterns =
    {
        "eval(", "<script", "/JavaScript", "/JS ",
        "powershell -Enc", "cmd.exe /c", "Invoke-WebRequest",
        "bitcoin wallet", "FromBase64String("
    };

    private static readonly Regex UrlOrIp = new(
        @"https?://[^\s\""<>]+|\b(?:\d{1,3}\.){3}\d{1,3}\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly AppDbContext _db;

    public DocumentScanner(AppDbContext db) => _db = db;

    public async IAsyncEnumerable<ScanStep> ScanStreamAsync(
        byte[] content, string fileName,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        yield return FileLoaded(content, fileName);
        await Task.Delay(StepDelayMs, ct);

        yield return MagicByteCheck(content);
        await Task.Delay(StepDelayMs, ct);

        yield return ExtensionMatch(content, fileName);
        await Task.Delay(StepDelayMs, ct);

        var extractedText = ExtractText(content, fileName, out var parseStatus);
        yield return parseStatus;
        await Task.Delay(StepDelayMs, ct);

        yield return PatternMatch(extractedText);
        await Task.Delay(StepDelayMs, ct);

        yield return await ThreatRegistryAsync(extractedText, ct);
    }

    public ScanVerdict Aggregate(IReadOnlyList<ScanStep> steps)
    {
        var level    = steps.Any(s => s.Status == ScanStepStatus.Blocked)    ? ScanLevel.Malicious
                     : steps.Any(s => s.Status == ScanStepStatus.Suspicious) ? ScanLevel.Suspicious
                     : ScanLevel.Clean;
        var findings = steps.Where(s => s.Status is ScanStepStatus.Blocked or ScanStepStatus.Suspicious)
                            .Select(s => s.Detail)
                            .Where(d => !string.IsNullOrEmpty(d))
                            .Select(d => d!)
                            .ToList();
        return new ScanVerdict(level, findings, steps.Count == 0 ? 0 : steps[0].Detail?.Length ?? 0);
    }

    private static ScanStep FileLoaded(byte[] c, string fn)
    {
        var size = c.Length;
        var ext  = Path.GetExtension(fn);
        if (size < MinBytes) return new ScanStep("File loaded", ScanStepStatus.Suspicious, $"size={size}B too small ({ext})");
        if (size > MaxBytes) return new ScanStep("File loaded", ScanStepStatus.Suspicious, $"size={size}B exceeds 50MB ({ext})");
        return new ScanStep("File loaded", ScanStepStatus.Clean, $"size={size}B ext={ext}");
    }

    private static ScanStep MagicByteCheck(byte[] c)
    {
        if (c.Length >= 2 && c[0] == 'M' && c[1] == 'Z')
            return new ScanStep("Magic-byte check", ScanStepStatus.Blocked, "PE/EXE header detected (MZ)");
        return new ScanStep("Magic-byte check", ScanStepStatus.Clean, MagicLabel(c));
    }

    private static string MagicLabel(byte[] c)
    {
        if (c.Length >= 4 && c[0] == '%' && c[1] == 'P' && c[2] == 'D' && c[3] == 'F') return "%PDF header";
        if (c.Length >= 2 && c[0] == 'P' && c[1] == 'K')                                return "PK zip";
        if (c.Length >= 3 && c[0] == 0xFF && c[1] == 0xD8 && c[2] == 0xFF)              return "JPEG";
        if (c.Length >= 8 && c[0] == 0x89 && c[1] == 'P' && c[2] == 'N' && c[3] == 'G') return "PNG";
        return "no known binary header";
    }

    private static ScanStep ExtensionMatch(byte[] c, string fn)
    {
        var ext = Path.GetExtension(fn).ToLowerInvariant();
        var head = MagicLabel(c);
        return ext switch
        {
            ".pdf" when !head.StartsWith("%PDF")  => new ScanStep("Extension vs content match", ScanStepStatus.Suspicious, $"ext=.pdf but header is '{head}'"),
            ".png" when head != "PNG"             => new ScanStep("Extension vs content match", ScanStepStatus.Suspicious, $"ext=.png but header is '{head}'"),
            ".jpg" or ".jpeg" when head != "JPEG" => new ScanStep("Extension vs content match", ScanStepStatus.Suspicious, $"ext={ext} but header is '{head}'"),
            ".pdf" or ".png" or ".jpg" or ".jpeg" or ".txt" or ".html" or ".js" or ".ps1" or ".sh"
                => new ScanStep("Extension vs content match", ScanStepStatus.Clean, $"ext={ext} consistent"),
            _   => new ScanStep("Extension vs content match", ScanStepStatus.Skipped, $"ext={ext} not checked")
        };
    }

    private static string ExtractText(byte[] c, string fn, out ScanStep status)
    {
        var ext = Path.GetExtension(fn).ToLowerInvariant();
        try
        {
            if (ext == ".pdf" && c.Length >= 4 && c[0] == '%' && c[1] == 'P')
            {
                using var pdf = PdfDocument.Open(c);
                var sb = new StringBuilder();
                foreach (var p in pdf.GetPages()) sb.AppendLine(p.Text);
                status = new ScanStep("Content parse", ScanStepStatus.Clean, $"pdf {pdf.NumberOfPages} page(s), {sb.Length} chars");
                return sb.ToString();
            }
            if (ext is ".txt" or ".html" or ".js" or ".ps1" or ".sh")
            {
                var text = Encoding.UTF8.GetString(c);
                status = new ScanStep("Content parse", ScanStepStatus.Clean, $"text {text.Length} chars");
                return text;
            }
        }
        catch (Exception ex)
        {
            status = new ScanStep("Content parse", ScanStepStatus.Suspicious, $"parse failed: {ex.GetType().Name}");
            return string.Empty;
        }
        status = new ScanStep("Content parse", ScanStepStatus.Skipped, "type not parsed in PoC");
        return string.Empty;
    }

    private static ScanStep PatternMatch(string text)
    {
        if (string.IsNullOrEmpty(text))
            return new ScanStep("Pattern match", ScanStepStatus.Skipped, "no text");
        var hits = Patterns.Where(p => text.Contains(p, StringComparison.OrdinalIgnoreCase)).ToList();
        return hits.Count == 0
            ? new ScanStep("Pattern match", ScanStepStatus.Clean, "no suspicious tokens")
            : new ScanStep("Pattern match", ScanStepStatus.Suspicious, $"hits: {string.Join(", ", hits)}");
    }

    private async Task<ScanStep> ThreatRegistryAsync(string text, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(text))
            return new ScanStep("Threat registry cross-check", ScanStepStatus.Skipped, "no text");
        var refs = UrlOrIp.Matches(text).Select(m => m.Value).Distinct().ToList();
        if (refs.Count == 0)
            return new ScanStep("Threat registry cross-check", ScanStepStatus.Skipped, "no URL/IP tokens");

        var threats = await _db.ThreatIps.AsNoTracking()
            .Where(t => refs.Contains(t.IpAddress))
            .Select(t => new { t.IpAddress, t.Severity })
            .ToListAsync(ct);
        if (threats.Count == 0)
            return new ScanStep("Threat registry cross-check", ScanStepStatus.Clean, $"{refs.Count} ref(s), 0 matches");

        var isBlocked = threats.Any(t => (int)t.Severity >= (int)Data.Entities.Severity.High);
        var detail    = $"matched {threats.Count}: {string.Join(", ", threats.Select(t => $"{t.IpAddress}({t.Severity})"))}";
        return new ScanStep("Threat registry cross-check",
            isBlocked ? ScanStepStatus.Blocked : ScanStepStatus.Suspicious, detail);
    }
}

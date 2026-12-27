namespace AIZTG.Core.Security;

public sealed record ScanStep(string Label, ScanStepStatus Status, string? Detail);

public sealed record ScanVerdict(ScanLevel Level, List<string> Findings, int BytesExamined);

public enum ScanStepStatus { Running, Clean, Suspicious, Blocked, Skipped }

public enum ScanLevel { Clean, Suspicious, Malicious }

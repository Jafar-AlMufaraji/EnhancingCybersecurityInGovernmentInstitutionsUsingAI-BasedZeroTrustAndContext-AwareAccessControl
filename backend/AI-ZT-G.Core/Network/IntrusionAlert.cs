using AIZTG.Data.Entities;

namespace AIZTG.Core.Network;

public sealed record IntrusionAlert(
    AnomalyKind Kind,
    Severity    Severity,
    string?     SourceIp,
    int?        EmployeeId,
    string      Evidence,
    DateTime    DetectedAtUtc);

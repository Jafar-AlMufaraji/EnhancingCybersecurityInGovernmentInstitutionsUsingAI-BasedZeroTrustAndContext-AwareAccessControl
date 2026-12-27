namespace AIZTG.Data.Seeders;

public sealed record SeedReport(
    int Departments,
    int Employees,
    int Devices,
    int Documents,
    int PolicyRules,
    int LoginLogs,
    int NormalLogs,
    int AnomalyLogs,
    int ThreatIps,
    int ThreatLow,
    int ThreatMedium,
    int ThreatHigh,
    int ThreatCritical);

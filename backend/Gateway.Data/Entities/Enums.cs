namespace AIZTG.Data.Entities;

public enum EmployeeRole
{
    Employee,
    Manager,
    Admin,
    SecurityOfficer
}

public enum ClearanceLevel
{
    Public,
    Internal,
    Confidential,
    TopSecret
}

public enum OsType
{
    Windows,
    Linux,
    MacOS,
    Other
}

public enum ResourceType
{
    Login,
    Document
}

public enum AccessDecision
{
    Allow,
    Mfa,
    Deny
}

public enum AnomalyKind
{
    BruteForce,
    PortScan,
    UnusualTraffic,
    NewDevice,
    MLAnomaly,
    PolicyDenied
}

public enum Severity
{
    Low,
    Medium,
    High,
    Critical
}

public enum ScanType
{
    Ping,
    PortScan,
    Resolve
}

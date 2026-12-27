namespace AIZTG.Core.Models;

public sealed record AuthResult(
    bool    CredentialsValid,
    int?    EmployeeId,
    string? FailureReason);

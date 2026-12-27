namespace AIZTG.Core.Models;

/// <summary>
/// DTO wrapping a session issued by ISessionManager.
/// Named SessionToken (not Session) to avoid clash with the Session EF entity.
/// </summary>
public sealed record SessionToken(
    Guid     SessionId,
    int      EmployeeId,
    DateTime IssuedAtUtc,
    DateTime IdleExpiresAtUtc,
    DateTime AbsoluteExpiresAtUtc);

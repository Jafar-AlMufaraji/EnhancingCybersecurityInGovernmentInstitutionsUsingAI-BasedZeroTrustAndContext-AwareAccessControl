using AIZTG.Core.Models;

namespace AIZTG.Core.Security;

public interface ISessionManager
{
    /// <summary>
    /// Creates a new session with 30-min idle expiry and 8-hour absolute expiry.
    /// Session id is Guid.NewGuid — 122 bits of randomness, never log the full value.
    /// </summary>
    Task<SessionToken> CreateAsync(int employeeId, CancellationToken ct = default);

    /// <summary>Returns true if the session exists and neither expiry has passed.</summary>
    Task<bool> IsValidAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>Hard-deletes the session row.</summary>
    Task RevokeAsync(Guid sessionId, CancellationToken ct = default);
}

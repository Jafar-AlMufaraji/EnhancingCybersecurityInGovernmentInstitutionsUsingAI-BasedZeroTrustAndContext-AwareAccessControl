using AIZTG.Core.Models;

namespace AIZTG.Core.Security;

public interface IAuthService
{
    /// <summary>
    /// يتحقق من اسم المستخدم وكلمة المرور عبر BCrypt. يسجّل كل محاولة في LoginLogs.
    /// Verifies credentials with BCrypt. Always performs one hash comparison to prevent
    /// username-enumeration timing leaks. Records every attempt to LoginLogs.
    /// </summary>
    Task<AuthResult> AuthenticateAsync(
        string username,
        string password,
        string clientIp,
        CancellationToken ct = default);
}

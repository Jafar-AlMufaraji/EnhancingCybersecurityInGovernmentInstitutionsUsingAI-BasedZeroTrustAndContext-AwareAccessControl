using AIZTG.Data.Entities;

namespace AIZTG.Core.Models;

/// <summary>
/// Immutable snapshot of a login or resource-access attempt.
/// Crosses every layer from UI → PEP → PE → PIPs → PA.
/// Optional <see cref="ResourceType"/> + <see cref="ResourceId"/> let callers scope the evaluation
/// to a specific resource (e.g. a Document). Defaults preserve the original login-scoped contract.
/// </summary>
public sealed record AccessContext(
    int          EmployeeId,
    string       Username,
    string       ClientIp,
    string       DeviceFingerprint,
    string?      DeviceId,
    DateTime     TimestampUtc,
    string       UserAgent,
    ResourceType ResourceType = ResourceType.Login,
    int?         ResourceId   = null);

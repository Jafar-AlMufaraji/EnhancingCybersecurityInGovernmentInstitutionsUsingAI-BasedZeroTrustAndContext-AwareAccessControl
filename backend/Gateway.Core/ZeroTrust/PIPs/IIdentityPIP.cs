namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// Resolves an employee id to an Identity score [0,100].
/// Inactive account → 0. Otherwise base 60 + role bonus (Admin/SecOfficer +20, Manager +15, Employee +10).
/// </summary>
public interface IIdentityPIP : IPolicyInformationPoint<int, double> { }

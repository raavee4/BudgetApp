namespace BudgetApp.Infrastructure.Configuration;

/// <summary>
/// Names of the authentication schemes used by the application.
/// </summary>
public static class AuthSchemes
{
    /// <summary>
    /// Scheme that accepts only MFA enrollment tokens.
    /// </summary>
    public const string MfaEnrollment = "MfaEnrollment";
}

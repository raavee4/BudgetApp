namespace BudgetApp.Features.Authentication.Login;

/// <summary>
/// Represents the result of a successful password check. Exactly one token is set.
/// </summary>
/// <param name="MfaChallengeToken">The short-lived token used to verify an MFA code (MFA already enabled).</param>
/// <param name="MfaEnrollmentToken">The short-lived token used to enroll in MFA (MFA not yet enabled).</param>
/// <param name="MfaEnrollmentRequired">Whether the user must enroll in MFA before getting a session.</param>
public record LoginResponse(
    string? MfaChallengeToken,
    string? MfaEnrollmentToken,
    bool MfaEnrollmentRequired);
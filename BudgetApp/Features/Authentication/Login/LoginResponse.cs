namespace BudgetApp.Features.Authentication.Login;

/// <summary>
/// Represents the result of a successful primary login requiring MFA verification.
/// </summary>
/// <param name="MfaChallengeToken">The short-lived token used in the MFA verification step.</param>
public record LoginResponse(
    string MfaChallengeToken);
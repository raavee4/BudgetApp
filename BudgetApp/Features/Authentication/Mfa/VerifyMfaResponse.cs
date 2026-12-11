namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents the authentication tokens issued after successful MFA verification.
/// </summary>
/// <param name="AccessToken">The signed JWT access token.</param>
/// <param name="RefreshToken">The refresh token for obtaining future access tokens.</param>
/// <param name="ExpiresAt">The UTC expiration time of the access token.</param>
public record VerifyMfaResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt);
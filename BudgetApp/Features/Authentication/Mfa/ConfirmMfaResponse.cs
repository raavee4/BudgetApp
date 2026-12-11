namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents the session tokens issued after MFA enrollment is confirmed.
/// </summary>
/// <param name="AccessToken">The signed JWT access token.</param>
/// <param name="RefreshToken">The refresh token for obtaining future access tokens.</param>
/// <param name="ExpiresAt">The UTC expiration time of the access token.</param>
public record ConfirmMfaResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt);

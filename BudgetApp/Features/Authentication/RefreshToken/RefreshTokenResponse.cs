namespace BudgetApp.Features.Authentication.RefreshToken;

/// <summary>
/// Represents the result of a refresh token exchange.
/// </summary>
/// <param name="AccessToken">New access token.</param>
/// <param name="RefreshToken">New refresh token.</param>
/// <param name="ExpiresAt">Access token expiration timestamp.</param>
public record RefreshTokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt);

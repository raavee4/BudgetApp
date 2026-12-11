namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Represents the tokens issued when a user session is created.
/// </summary>
/// <param name="AccessToken">The signed JWT access token.</param>
/// <param name="RefreshToken">The persisted refresh token value.</param>
/// <param name="ExpiresAt">The UTC expiration time of the access token.</param>
public record SessionTokens(string AccessToken, string RefreshToken, DateTime ExpiresAt);

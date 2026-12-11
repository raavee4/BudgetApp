using BudgetApp.Models;

namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Provides methods for generating JWT access and refresh tokens.
/// </summary>
public interface IJwtService
{
    /// <summary>
    /// Generates a signed access token for a user.
    /// </summary>
    /// <param name="user">The user for whom the token is generated.</param>
    /// <returns>A signed JWT access token string.</returns>
    string GenerateAccessToken(ApplicationUser user);

    /// <summary>
    /// Generates a cryptographically secure refresh token value.
    /// </summary>
    /// <returns>A refresh token string.</returns>
    string GenerateRefreshToken();

    /// <summary>
    /// Generates a short-lived MFA challenge token for a user.
    /// </summary>
    /// <param name="user">The user for whom the challenge token is generated.</param>
    /// <returns>A signed JWT challenge token.</returns>
    string GenerateMfaChallengeToken(ApplicationUser user);

    /// <summary>
    /// Generates a short-lived token that only authorizes MFA enrollment endpoints.
    /// </summary>
    /// <param name="user">The user who must enroll in MFA.</param>
    /// <returns>A signed JWT enrollment token.</returns>
    string GenerateMfaEnrollmentToken(ApplicationUser user);

    /// <summary>
    /// Validates an MFA challenge token and returns the associated user identifier.
    /// </summary>
    /// <param name="challengeToken">The challenge token to validate.</param>
    /// <returns>The user identifier when valid; otherwise, <see langword="null"/>.</returns>
    string? ValidateMfaChallengeToken(string challengeToken);
}

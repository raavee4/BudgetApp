using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using BudgetApp.Infrastructure.Configuration;
using BudgetApp.Models;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Generates JWT access tokens, MFA challenge tokens,
/// and secure refresh token values.
/// </summary>
public class JwtService : IJwtService
{
    private readonly JwtOptions _jwtOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="JwtService"/> class.
    /// </summary>
    /// <param name="jwtOptions">The configured JWT options.</param>
    public JwtService(IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;
    }

    /// <summary>
    /// Generates a signed access token for a user.
    /// </summary>
    /// <param name="user">The user for whom the access token is generated.</param>
    /// <returns>A signed JWT access token string.</returns>
    public string GenerateAccessToken(ApplicationUser user)
    {
        var key = _jwtOptions.Key;

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key!));

        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email!)
        ]);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwtOptions.Issuer,
            Audience = _jwtOptions.Audience,
            Subject = claims,
            Expires = DateTime.UtcNow.AddMinutes(
                _jwtOptions.AccessTokenMinutes),
            SigningCredentials = credentials
        };

        var handler = new JsonWebTokenHandler();

        return handler.CreateToken(descriptor);
    }

    /// <summary>
    /// Generates a cryptographically secure refresh token value.
    /// </summary>
    /// <returns>A refresh token string.</returns>
    public string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    /// <summary>
    /// Generates a short-lived MFA challenge token for a user.
    /// </summary>
    /// <param name="user">The user for whom the challenge token is generated.</param>
    /// <returns>A signed JWT challenge token.</returns>
    public string GenerateMfaChallengeToken(ApplicationUser user)
    {
        return CreateScopedToken(user, _jwtOptions.ChallengeAudience, "mfa_challenge", TimeSpan.FromMinutes(5));
    }

    /// <summary>
    /// Generates a short-lived MFA enrollment token for a user who has not enabled MFA yet.
    /// </summary>
    /// <param name="user">The user who must enroll in MFA.</param>
    /// <returns>A signed JWT enrollment token.</returns>
    public string GenerateMfaEnrollmentToken(ApplicationUser user)
    {
        return CreateScopedToken(user, _jwtOptions.EnrollmentAudience, "mfa_enrollment", TimeSpan.FromMinutes(10));
    }

    private string CreateScopedToken(ApplicationUser user, string audience, string tokenType, TimeSpan lifetime)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key!));

        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim("token_type", tokenType)
        ]);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwtOptions.Issuer,
            Audience = audience,
            Subject = claims,
            Expires = DateTime.UtcNow.Add(lifetime),
            SigningCredentials = credentials
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    /// <summary>
    /// Validates an MFA challenge token and extracts its user identifier.
    /// </summary>
    /// <param name="challengeToken">The challenge token to validate.</param>
    /// <returns>The user identifier when valid; otherwise, <see langword="null"/>.</returns>
    public string? ValidateMfaChallengeToken(string challengeToken)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();

            var principal = tokenHandler.ValidateToken(challengeToken, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _jwtOptions.Issuer,

                ValidateAudience = true,
                ValidAudience = _jwtOptions.ChallengeAudience,

                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key!)),

                ClockSkew = TimeSpan.Zero
            },
                    out _);

            var tokenType = principal.FindFirst("token_type")?.Value;

            if (tokenType != "mfa_challenge")
            {
                return null;
            }

            return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }
        catch
        {
            return null;
        }
    }
}

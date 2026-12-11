namespace BudgetApp.Infrastructure.Configuration;

/// <summary>
/// JWT configuration values loaded from application settings.
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// Gets or sets the signing key.
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// Gets or sets the expected token issuer.
    /// </summary>
    public string Issuer { get; set; }

    /// <summary>
    /// Gets or sets the expected token audience.
    /// </summary>
    public string Audience { get; set; }

    /// <summary>
    /// Gets or sets the access token lifetime in minutes.
    /// </summary>
    public int AccessTokenMinutes { get; set; }

    /// <summary>
    /// Gets or sets the refresh token lifetime in days.
    /// </summary>
    public int RefreshTokenDays { get; set; }

    /// <summary>
    /// Gets the audience used for MFA challenge tokens.
    /// </summary>
    public string ChallengeAudience => $"{Audience}:mfa-challenge";

    /// <summary>
    /// Gets the audience used for MFA enrollment tokens.
    /// </summary>
    public string EnrollmentAudience => $"{Audience}:mfa-enrollment";
}

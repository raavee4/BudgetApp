using Microsoft.AspNetCore.Identity;

namespace BudgetApp.Models;

/// <summary>
/// Represents an authenticated application user.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Gets or sets the user's first name.
    /// </summary>
    public string FirstName { get; set; }

    /// <summary>
    /// Gets or sets the user's last name.
    /// </summary>
    public string LastName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multi-factor authentication is enabled.
    /// </summary>
    public bool MfaEnabled { get; set; }

    /// <summary>
    /// Gets or sets the protected (encrypted) secret used for multi-factor authentication.
    /// </summary>
    public string? MfaSecret { get; set; }

    /// <summary>
    /// Gets or sets the last accepted TOTP time step, used to prevent code replay.
    /// </summary>
    public long MfaLastUsedTimeStep { get; set; }
}

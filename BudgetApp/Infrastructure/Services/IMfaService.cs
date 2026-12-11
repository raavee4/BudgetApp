using BudgetApp.Models;

namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Provides MFA secret generation, protection at rest, and TOTP verification.
/// </summary>
public interface IMfaService
{
    /// <summary>
    /// Generates a new random Base32-encoded TOTP secret.
    /// </summary>
    /// <returns>The plain-text Base32 secret.</returns>
    string GenerateSecret();

    /// <summary>
    /// Encrypts a plain-text secret for storage.
    /// </summary>
    /// <param name="secret">The plain-text Base32 secret.</param>
    /// <returns>The protected secret.</returns>
    string ProtectSecret(string secret);

    /// <summary>
    /// Builds an otpauth:// provisioning URI that authenticator apps (for example 2FAS) can import from a QR code.
    /// </summary>
    /// <param name="email">The account label shown in the authenticator app.</param>
    /// <param name="secret">The plain-text Base32 secret.</param>
    /// <returns>The otpauth URI.</returns>
    string BuildOtpAuthUri(string email, string secret);

    /// <summary>
    /// Verifies a TOTP code against the user's stored secret and rejects replayed codes.
    /// On success, records the matched time step on the user; the caller must persist the user.
    /// </summary>
    /// <param name="user">The user whose secret is used.</param>
    /// <param name="code">The code supplied by the user.</param>
    /// <returns><see langword="true"/> if the code is valid and has not been used before.</returns>
    bool TryVerifyCode(ApplicationUser user, string code);
}

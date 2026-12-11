namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents the MFA setup output for a user.
/// </summary>
/// <param name="Secret">The generated base32-encoded MFA secret (manual-entry fallback).</param>
/// <param name="OtpAuthUri">The otpauth URI the frontend renders as a QR code.</param>
public record SetupMfaResponse(string Secret, string OtpAuthUri);

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents the MFA setup output for a user.
/// </summary>
/// <param name="Secret">The generated base32-encoded MFA secret.</param>
public record SetupMfaResponse
(string Secret);

using BudgetApp.Models;

using Microsoft.AspNetCore.DataProtection;

using OtpNet;

namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Default <see cref="IMfaService"/> using Otp.NET and ASP.NET Core Data Protection.
/// </summary>
public class MfaService : IMfaService
{
    private const string ProtectorPurpose = "BudgetApp.Mfa.Secret.v1";
    private const string AuthenticatorIssuer = "BudgetApp";
    private static readonly VerificationWindow VerificationWindow = new(previous: 1, future: 1);

    private readonly IDataProtector _protector;

    /// <summary>
    /// Initializes a new instance of the <see cref="MfaService"/> class.
    /// </summary>
    /// <param name="dataProtectionProvider">The data protection provider.</param>
    public MfaService(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
    }

    /// <inheritdoc />
    public string GenerateSecret()
    {
        return Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
    }

    /// <inheritdoc />
    public string ProtectSecret(string secret)
    {
        return _protector.Protect(secret);
    }

    /// <inheritdoc />
    public string BuildOtpAuthUri(string email, string secret)
    {
        var issuer = Uri.EscapeDataString(AuthenticatorIssuer);
        var label = Uri.EscapeDataString(email);

        return $"otpauth://totp/{issuer}:{label}?secret={secret}&issuer={issuer}&algorithm=SHA1&digits=6&period=30";
    }

    /// <inheritdoc />
    public bool TryVerifyCode(ApplicationUser user, string code)
    {
        if (string.IsNullOrWhiteSpace(user.MfaSecret) || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var secret = _protector.Unprotect(user.MfaSecret);
        var totp = new Totp(Base32Encoding.ToBytes(secret));

        if (!totp.VerifyTotp(code, out var timeStepMatched, VerificationWindow))
        {
            return false;
        }

        if (timeStepMatched <= user.MfaLastUsedTimeStep)
        {
            return false;
        }

        user.MfaLastUsedTimeStep = timeStepMatched;
        return true;
    }
}

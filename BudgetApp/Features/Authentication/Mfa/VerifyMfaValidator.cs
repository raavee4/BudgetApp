using FluentValidation;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Validates MFA verification input.
/// </summary>
public class VerifyMfaValidator : AbstractValidator<VerifyMfaCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VerifyMfaValidator"/> class.
    /// </summary>
    public VerifyMfaValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Length(6).Matches("^[0-9]{6}$");
    }
}

using FluentValidation;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Validates MFA confirmation input.
/// </summary>
public class ConfirmMfaValidator : AbstractValidator<ConfirmMfaCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfirmMfaValidator"/> class.
    /// </summary>
    public ConfirmMfaValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Length(6).Matches("^[0-9]{6}$");
    }
}

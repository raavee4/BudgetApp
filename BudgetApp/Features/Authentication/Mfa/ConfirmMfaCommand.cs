using MediatR;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents a request to confirm MFA setup by submitting a valid code.
/// </summary>
/// <param name="Code">The time-based one-time password from the authenticator app.</param>
public record ConfirmMfaCommand(string Code) : IRequest<ConfirmMfaResponse>;

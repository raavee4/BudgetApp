using MediatR;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents a request to verify an MFA code using a challenge token.
/// </summary>
/// <param name="ChallengeToken">The MFA challenge token issued after primary authentication.</param>
/// <param name="Code">The time-based one-time password provided by the user.</param>
public record VerifyMfaCommand(
    string ChallengeToken,
    string Code
) : IRequest<VerifyMfaResponse>;
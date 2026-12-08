using MediatR;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Represents a request to configure MFA for the current authenticated user.
/// </summary>
public record SetupMfaCommand : IRequest<SetupMfaResponse>;

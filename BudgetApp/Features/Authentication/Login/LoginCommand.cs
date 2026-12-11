using MediatR;

namespace BudgetApp.Features.Authentication.Login;

/// <summary>
/// Represents a request to authenticate a user.
/// </summary>
/// <param name="Email">The user email.</param>
/// <param name="Password">The user password.</param>
public record LoginCommand(
    string Email,
    string Password
    ) : IRequest<LoginResponse>;

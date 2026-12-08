using MediatR;

namespace BudgetApp.Features.Authentication.Register;

/// <summary>
/// Represents a request to register a new user account.
/// </summary>
/// <param name="FirstName">User first name.</param>
/// <param name="LastName">User last name.</param>
/// <param name="Email">User email.</param>
/// <param name="PhoneNumber">User phone number.</param>
/// <param name="Password">User password.</param>
/// <param name="ConfirmPassword">Password confirmation.</param>
public record RegisterCommand(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string Password,
    string ConfirmPassword
    ) : IRequest<RegisterResponse>;

namespace BudgetApp.Features.Authentication.Register;

/// <summary>
/// Represents the result of a successful registration.
/// </summary>
/// <param name="UserId">Created user identifier.</param>
/// <param name="Email">Created user email.</param>
public record RegisterResponse(string UserId,
     string Email);

using MediatR;

namespace BudgetApp.Features.Authentication.Logout;

/// <summary>
/// Represents a request to revoke a refresh token.
/// </summary>
/// <param name="RefreshToken">Refresh token to revoke.</param>
public record LogoutCommand(string RefreshToken) : IRequest;

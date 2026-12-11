using MediatR;

namespace BudgetApp.Features.Authentication.RefreshToken;

/// <summary>
/// Represents a request to exchange a refresh token for new tokens.
/// </summary>
/// <param name="RefreshToken">The current refresh token value.</param>
public record RefreshTokenCommand(string RefreshToken) : IRequest<RefreshTokenResponse>;

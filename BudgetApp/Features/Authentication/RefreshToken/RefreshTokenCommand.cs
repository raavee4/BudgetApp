using MediatR;
namespace BudgetApp.Features.Authentication.RefreshToken;

public record RefreshTokenCommand(string RefreshToken) : IRequest<RefreshTokenResponse>;
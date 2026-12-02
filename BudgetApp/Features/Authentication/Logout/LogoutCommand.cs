using MediatR;
namespace BudgetApp.Features.Authentication.Logout;

public record LogoutCommand(string RefreshToken) : IRequest;

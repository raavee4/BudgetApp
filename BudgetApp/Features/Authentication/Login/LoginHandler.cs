using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Infrastructure.Configuration;
using BudgetApp.Infrastructure.Services;
using BudgetApp.Models;

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BudgetApp.Features.Authentication.Login;

public class LoginHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly JwtOptions _jwtOptions;
    private readonly AppDbContext _context;
    public LoginHandler(UserManager<ApplicationUser> userManager, IJwtService jwtService, IOptions<JwtOptions> jwtOptions, AppDbContext context)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _jwtOptions = jwtOptions.Value;
        _context = context;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
        }

        var isValidPassword = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!isValidPassword)
        {
            throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
        }

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = new Models.RefreshToken
        {
            Token = _jwtService.GenerateRefreshToken(),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new LoginResponse(accessToken, refreshToken.Token, DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes));
    }
}

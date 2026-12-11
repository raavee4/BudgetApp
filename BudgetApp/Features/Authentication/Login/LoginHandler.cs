using BudgetApp.Common.Exceptions;
using BudgetApp.Infrastructure.Services;
using BudgetApp.Models;

using MediatR;

using Microsoft.AspNetCore.Identity;

namespace BudgetApp.Features.Authentication.Login;

/// <summary>
/// Validates user credentials and issues an MFA challenge token.
/// </summary>
public class LoginHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginHandler"/> class.
    /// </summary>
    /// <param name="userManager">The ASP.NET Identity user manager.</param>
    /// <param name="jwtService">The JWT service used to generate MFA challenge tokens.</param>
    public LoginHandler(UserManager<ApplicationUser> userManager, IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    /// <summary>
    /// Validates login credentials and returns an MFA challenge token, or an enrollment token
    /// when the user has not enabled MFA yet (MFA is mandatory for all accounts).
    /// </summary>
    /// <param name="request">The login request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The MFA challenge or enrollment token response.</returns>
    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            throw new AppException("Too many failed attempts. Try again later.", StatusCodes.Status429TooManyRequests);
        }

        var isValidPassword = await _userManager.CheckPasswordAsync(user, request.Password);

        if (!isValidPassword)
        {
            await _userManager.AccessFailedAsync(user);
            throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
        }

        if (!user.MfaEnabled)
        {
            return new LoginResponse(null, _jwtService.GenerateMfaEnrollmentToken(user), true);
        }

        return new LoginResponse(_jwtService.GenerateMfaChallengeToken(user), null, false);
    }
}
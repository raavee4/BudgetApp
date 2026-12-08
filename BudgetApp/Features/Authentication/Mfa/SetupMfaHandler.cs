using BudgetApp.Common.Exceptions;
using BudgetApp.Infrastructure.Services;
using BudgetApp.Models;

using MediatR;

using Microsoft.AspNetCore.Identity;

using OtpNet;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Handles MFA setup for the currently authenticated user.
/// </summary>
public class SetupMfaHandler : IRequestHandler<SetupMfaCommand, SetupMfaResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupMfaHandler"/> class.
    /// </summary>
    /// <param name="userManager">The ASP.NET Identity user manager.</param>
    /// <param name="userService">The service providing current user context.</param>
    public SetupMfaHandler(UserManager<ApplicationUser> userManager, IUserService userService)
    {
        _userManager = userManager;
        _userService = userService;
    }

    /// <summary>
    /// Generates and stores a new MFA secret for the current user.
    /// </summary>
    /// <param name="request">The MFA setup request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The generated MFA secret.</returns>
    public async Task<SetupMfaResponse> Handle(SetupMfaCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(_userService.UserId);
        if (user is null)
        {
            throw new UnauthorizedAccessException();
        }

        if (!string.IsNullOrWhiteSpace(user.MfaSecret))
        {
            throw new AppException("MFA is already configured.", StatusCodes.Status400BadRequest);
        }

        var secret = KeyGeneration.GenerateRandomKey(20);
        var base32Secret = Base32Encoding.ToString(secret);
        user.MfaSecret = base32Secret;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw new AppException("Failed to configure MFA.", StatusCodes.Status500InternalServerError);
        }

        return new SetupMfaResponse(base32Secret);
    }
}

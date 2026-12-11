using BudgetApp.Common.Exceptions;
using BudgetApp.Infrastructure.Services;
using BudgetApp.Models;

using MediatR;

using Microsoft.AspNetCore.Identity;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Confirms MFA enrollment, enables MFA, and issues the first session.
/// </summary>
public class ConfirmMfaHandler : IRequestHandler<ConfirmMfaCommand, ConfirmMfaResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserService _userService;
    private readonly IMfaService _mfaService;
    private readonly ISessionService _sessionService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfirmMfaHandler"/> class.
    /// </summary>
    /// <param name="userManager">The ASP.NET Identity user manager.</param>
    /// <param name="userService">The service providing current user context.</param>
    /// <param name="mfaService">The MFA service.</param>
    /// <param name="sessionService">The session service.</param>
    public ConfirmMfaHandler(
        UserManager<ApplicationUser> userManager,
        IUserService userService,
        IMfaService mfaService,
        ISessionService sessionService)
    {
        _userManager = userManager;
        _userService = userService;
        _mfaService = mfaService;
        _sessionService = sessionService;
    }

    /// <summary>
    /// Verifies the supplied code, enables MFA, and issues access and refresh tokens.
    /// </summary>
    /// <param name="request">The confirmation request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The issued session tokens.</returns>
    public async Task<ConfirmMfaResponse> Handle(ConfirmMfaCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(_userService.UserId)
            ?? throw new UnauthorizedAccessException();

        if (user.MfaEnabled)
        {
            throw new AppException("MFA is already configured.", StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(user.MfaSecret))
        {
            throw new AppException("MFA setup has not been started.", StatusCodes.Status400BadRequest);
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            throw new AppException("Too many failed attempts. Try again later.", StatusCodes.Status429TooManyRequests);
        }

        if (!_mfaService.TryVerifyCode(user, request.Code))
        {
            await _userManager.AccessFailedAsync(user);
            throw new AppException("Invalid MFA code.", StatusCodes.Status400BadRequest);
        }

        user.MfaEnabled = true;
        await _userManager.ResetAccessFailedCountAsync(user);
        await _userManager.UpdateAsync(user);

        var session = await _sessionService.CreateSessionAsync(user, cancellationToken);

        return new ConfirmMfaResponse(session.AccessToken, session.RefreshToken, session.ExpiresAt);
    }
}

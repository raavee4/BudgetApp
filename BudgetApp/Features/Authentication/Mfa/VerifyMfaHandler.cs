using BudgetApp.Common.Exceptions;
using BudgetApp.Infrastructure.Services;
using BudgetApp.Models;

using MediatR;

using Microsoft.AspNetCore.Identity;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Handles MFA verification and issues access and refresh tokens.
/// </summary>
public class VerifyMfaHandler
    : IRequestHandler<VerifyMfaCommand, VerifyMfaResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IMfaService _mfaService;
    private readonly ISessionService _sessionService;

    /// <summary>
    /// Initializes a new instance of the <see cref="VerifyMfaHandler"/> class.
    /// </summary>
    /// <param name="userManager">The ASP.NET Identity user manager.</param>
    /// <param name="jwtService">The JWT service used to validate challenge tokens.</param>
    /// <param name="mfaService">The MFA service.</param>
    /// <param name="sessionService">The session service.</param>
    public VerifyMfaHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        IMfaService mfaService,
        ISessionService sessionService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _mfaService = mfaService;
        _sessionService = sessionService;
    }

    /// <summary>
    /// Verifies an MFA code and returns issued authentication tokens.
    /// </summary>
    /// <param name="request">The MFA verification request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The generated access and refresh tokens.</returns>
    public async Task<VerifyMfaResponse> Handle(VerifyMfaCommand request, CancellationToken cancellationToken)
    {
        var userId = _jwtService.ValidateMfaChallengeToken(request.ChallengeToken);

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new AppException("Invalid MFA challenge token.", StatusCodes.Status401Unauthorized);
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            throw new AppException("User not found.", StatusCodes.Status401Unauthorized);
        }

        if (!user.MfaEnabled || string.IsNullOrWhiteSpace(user.MfaSecret))
        {
            throw new AppException("MFA is not configured.", StatusCodes.Status400BadRequest);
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

        await _userManager.ResetAccessFailedCountAsync(user);
        await _userManager.UpdateAsync(user);

        var session = await _sessionService.CreateSessionAsync(user, cancellationToken);

        return new VerifyMfaResponse(session.AccessToken, session.RefreshToken, session.ExpiresAt);
    }
}

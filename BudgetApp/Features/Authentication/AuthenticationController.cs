using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Features.Authentication.Login;
using BudgetApp.Features.Authentication.Logout;
using BudgetApp.Features.Authentication.Mfa;
using BudgetApp.Features.Authentication.RefreshToken;
using BudgetApp.Features.Authentication.Register;
using BudgetApp.Infrastructure.Configuration;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BudgetApp.Features.Authentication;

/// <summary>
/// Exposes authentication endpoints for registration, login, refresh, logout, and session checks.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthenticationController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly JwtOptions _jwtOptions;
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthenticationController"/> class.
    /// </summary>
    /// <param name="mediator">Mediator for command/query dispatch.</param>
    /// <param name="jwtOptions">JWT configuration options.</param>
    /// <param name="context">Application database context.</param>
    public AuthenticationController(IMediator mediator, IOptions<JwtOptions> jwtOptions, AppDbContext context)
    {
        _mediator = mediator;
        _jwtOptions = jwtOptions.Value;
        _context = context;
    }

    /// <summary>
    /// Registers a new user account.
    /// </summary>
    /// <param name="command">Registration request.</param>
    /// <returns>The created user identity details.</returns>
    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register([FromBody] RegisterCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    /// <summary>
    /// Authenticates a user and returns token details.
    /// </summary>
    /// <param name="command">Login request credentials.</param>
    /// <returns>Access token payload.</returns>
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
    [FromBody] LoginCommand command)
    {
        var result = await _mediator.Send(command);

        return Ok(result);
    }

    /// <summary>
    /// Refreshes an expired or expiring access token using a refresh token cookie.
    /// </summary>
    /// <returns>New token payload.</returns>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new AppException("Refresh token not found.", StatusCodes.Status401Unauthorized);
        }
        var result = await _mediator.Send(new RefreshTokenCommand(refreshToken));

        SetRefreshTokenCookie(result.RefreshToken);

        return Ok(new
        {
            accessToken = result.AccessToken,
            expiresAt = result.ExpiresAt
        });
    }

    /// <summary>
    /// Revokes the current refresh token session.
    /// </summary>
    /// <returns>No content.</returns>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return NoContent();
        }
        await _mediator.Send(new LogoutCommand(refreshToken));
        Response.Cookies.Delete("refreshToken");
        return NoContent();
    }

    /// <summary>
    /// Checks whether an active session exists for the refresh token cookie.
    /// </summary>
    /// <returns>Session status payload.</returns>
    [HttpGet("session")]
    public async Task<IActionResult> Session()
    {
        var token = Request.Cookies["refreshToken"];

        if (string.IsNullOrWhiteSpace(token))
        {
            return Ok(new { sessionExists = false });
        }

        var refreshToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(x => x.Token == token);

        return Ok(new
        {
            sessionExists =
                refreshToken is not null &&
                refreshToken.IsActive
        });
    }

    /// <summary>
    /// Starts MFA enrollment and returns the secret and otpauth URI for the QR code.
    /// Requires an MFA enrollment token.
    /// </summary>
    /// <returns>The MFA secret and otpauth URI.</returns>
    [Authorize(AuthenticationSchemes = AuthSchemes.MfaEnrollment)]
    [HttpPost("mfa/setup")]
    public async Task<ActionResult<SetupMfaResponse>> SetupMfa()
    {
        var result = await _mediator.Send(new SetupMfaCommand());
        return Ok(result);
    }

    /// <summary>
    /// Confirms MFA enrollment with a valid code, enables MFA, and starts the user's first session.
    /// Requires an MFA enrollment token.
    /// </summary>
    /// <param name="command">The confirmation request.</param>
    /// <returns>The access token payload; the refresh token is set as a cookie.</returns>
    [Authorize(AuthenticationSchemes = AuthSchemes.MfaEnrollment)]
    [HttpPost("mfa/confirm")]
    public async Task<IActionResult> ConfirmMfa([FromBody] ConfirmMfaCommand command)
    {
        var result = await _mediator.Send(command);

        SetRefreshTokenCookie(result.RefreshToken);

        return Ok(new
        {
            accessToken = result.AccessToken,
            expiresAt = result.ExpiresAt
        });
    }

    /// <summary>
    /// Verifies an MFA code and completes login.
    /// </summary>
    /// <param name="command">The MFA verification request.</param>
    /// <returns>The access token payload.</returns>
    [HttpPost("login/mfa")]
    public async Task<IActionResult> VerifyMfa([FromBody] VerifyMfaCommand command)
    {
        var result = await _mediator.Send(command);

        SetRefreshTokenCookie(result.RefreshToken);

        return Ok(new
        {
            accessToken = result.AccessToken,
            expiresAt = result.ExpiresAt
        });
    }

    private void SetRefreshTokenCookie(string refreshToken)
    {
        Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        });
    }

}

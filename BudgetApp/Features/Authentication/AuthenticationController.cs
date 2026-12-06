using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Features.Authentication.Login;
using BudgetApp.Features.Authentication.Logout;
using BudgetApp.Features.Authentication.RefreshToken;
using BudgetApp.Features.Authentication.Register;
using BudgetApp.Infrastructure.Configuration;

using MediatR;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BudgetApp.Features.Authentication;

[ApiController]
[Route("api/auth")]
public class AuthenticationController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly JwtOptions _jwtOptions;
    private readonly AppDbContext _context;
    public AuthenticationController(IMediator mediator, IOptions<JwtOptions> jwtOptions, AppDbContext context)
    {
        _mediator = mediator;
        _jwtOptions = jwtOptions.Value;
        _context = context;
    }

    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register([FromBody] RegisterCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginCommand command)
    {
        var result = await _mediator.Send(command);

        Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        });
        return Ok(new
        {
            accessToken = result.AccessToken,
            expiresAt = result.ExpiresAt
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new AppException("Refresh token not found.", StatusCodes.Status401Unauthorized);
        }
        var result = await _mediator.Send(new RefreshTokenCommand(refreshToken));

        Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        });

        return Ok(new
        {
            accessToken = result.AccessToken,
            expiresAt = result.ExpiresAt
        });
    }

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
}

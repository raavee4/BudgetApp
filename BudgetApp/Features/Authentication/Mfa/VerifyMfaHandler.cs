using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Infrastructure.Configuration;
using BudgetApp.Infrastructure.Services;
using BudgetApp.Models;

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

using OtpNet;

namespace BudgetApp.Features.Authentication.Mfa;

/// <summary>
/// Handles MFA verification and issues access and refresh tokens.
/// </summary>
public class VerifyMfaHandler
    : IRequestHandler<VerifyMfaCommand, VerifyMfaResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly AppDbContext _context;
    private readonly JwtOptions _jwtOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="VerifyMfaHandler"/> class.
    /// </summary>
    /// <param name="userManager">The ASP.NET Identity user manager.</param>
    /// <param name="jwtService">The JWT service used to validate and issue tokens.</param>
    /// <param name="context">The application database context.</param>
    /// <param name="jwtOptions">The JWT configuration options.</param>
    public VerifyMfaHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService,
        AppDbContext context,
        IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _context = context;
        _jwtOptions = jwtOptions.Value;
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

        if (string.IsNullOrWhiteSpace(user.MfaSecret))
        {
            throw new AppException("MFA is not configured.", StatusCodes.Status400BadRequest);
        }

        var totp = new Totp(Base32Encoding.ToBytes(user.MfaSecret));

        var isValid = totp.VerifyTotp(request.Code, out _);

        if (!isValid)
        {
            throw new AppException("Invalid MFA code.", StatusCodes.Status400BadRequest);
        }

        var accessToken = _jwtService.GenerateAccessToken(user);

        var refreshToken = new Models.RefreshToken
        {
            Token = _jwtService.GenerateRefreshToken(),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(
                    _jwtOptions.RefreshTokenDays)
        };

        _context.RefreshTokens.Add(refreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        return new VerifyMfaResponse(
            accessToken,
            refreshToken.Token,
            DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes));
    }
}
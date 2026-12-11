using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Infrastructure.Configuration;
using BudgetApp.Infrastructure.Services;

using MediatR;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BudgetApp.Features.Authentication.RefreshToken;

/// <summary>
/// Handles refresh token rotation and new access token issuance.
/// </summary>
public class RefreshTokenHandler : IRequestHandler<RefreshTokenCommand, RefreshTokenResponse>
{
    private readonly AppDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly JwtOptions _jwtOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="RefreshTokenHandler"/> class.
    /// </summary>
    /// <param name="context">Application database context.</param>
    /// <param name="jwtService">JWT generation service.</param>
    /// <param name="jwtOptions">JWT configuration options.</param>
    public RefreshTokenHandler(AppDbContext context, IJwtService jwtService, IOptions<JwtOptions> jwtOptions)
    {
        _context = context;
        _jwtService = jwtService;
        _jwtOptions = jwtOptions.Value;
    }

    /// <summary>
    /// Validates and rotates a refresh token.
    /// </summary>
    /// <param name="request">Refresh token request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New access and refresh token details.</returns>
    public async Task<RefreshTokenResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var refreshToken = await _context.RefreshTokens.Include(x => x.User).FirstOrDefaultAsync(x => x.Token == request.RefreshToken, cancellationToken);
        if (refreshToken is null)
        {
            throw new AppException("Invalid refresh token.", StatusCodes.Status401Unauthorized);
        }
        if (!refreshToken.IsActive)
        {
            throw new AppException("Invalid refresh token.", StatusCodes.Status401Unauthorized);
        }

        var accessToken = _jwtService.GenerateAccessToken(refreshToken.User);
        refreshToken.RevokedAt = DateTime.UtcNow;

        var newRefreshToken = new Models.RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = _jwtService.GenerateRefreshToken(),
            UserId = refreshToken.UserId,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        };

        _context.RefreshTokens.Add(newRefreshToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new RefreshTokenResponse(
            accessToken,
            newRefreshToken.Token,
            DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes));
    }
}

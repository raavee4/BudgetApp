using BudgetApp.Data;
using BudgetApp.Infrastructure.Configuration;
using BudgetApp.Models;

using Microsoft.Extensions.Options;

namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Default <see cref="ISessionService"/> backed by <see cref="IJwtService"/> and the database.
/// </summary>
public class SessionService : ISessionService
{
    private readonly IJwtService _jwtService;
    private readonly AppDbContext _context;
    private readonly JwtOptions _jwtOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionService"/> class.
    /// </summary>
    /// <param name="jwtService">The JWT service.</param>
    /// <param name="context">The application database context.</param>
    /// <param name="jwtOptions">The JWT configuration options.</param>
    public SessionService(IJwtService jwtService, AppDbContext context, IOptions<JwtOptions> jwtOptions)
    {
        _jwtService = jwtService;
        _context = context;
        _jwtOptions = jwtOptions.Value;
    }

    /// <inheritdoc />
    public async Task<SessionTokens> CreateSessionAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var accessToken = _jwtService.GenerateAccessToken(user);

        var refreshToken = new RefreshToken
        {
            Token = _jwtService.GenerateRefreshToken(),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        };

        _context.RefreshTokens.Add(refreshToken);

        await _context.SaveChangesAsync(cancellationToken);

        return new SessionTokens(
            accessToken,
            refreshToken.Token,
            DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes));
    }
}

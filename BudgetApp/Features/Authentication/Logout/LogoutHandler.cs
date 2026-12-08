using BudgetApp.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Features.Authentication.Logout;

/// <summary>
/// Handles refresh token revocation during logout.
/// </summary>
public class LogoutHandler : IRequestHandler<LogoutCommand>
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogoutHandler"/> class.
    /// </summary>
    /// <param name="context">Application database context.</param>
    public LogoutHandler(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Revokes the provided refresh token if it exists.
    /// </summary>
    /// <param name="request">Logout request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var refreshToken = await _context.RefreshTokens.FirstOrDefaultAsync(x => x.Token == request.RefreshToken, cancellationToken);
        if (refreshToken is not null)
        {
            refreshToken.RevokedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

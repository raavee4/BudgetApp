using BudgetApp.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Features.Authentication.Logout;

public class LogoutHandler : IRequestHandler<LogoutCommand>
{
    private readonly AppDbContext _context;
    public LogoutHandler(AppDbContext context)
    {
        _context = context;
    }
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

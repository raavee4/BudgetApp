using BudgetApp.Models;

namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Creates authenticated sessions (access token plus persisted refresh token).
/// </summary>
public interface ISessionService
{
    /// <summary>
    /// Issues an access token and a new persisted refresh token for a user.
    /// </summary>
    /// <param name="user">The fully authenticated user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The issued session tokens.</returns>
    Task<SessionTokens> CreateSessionAsync(ApplicationUser user, CancellationToken cancellationToken);
}

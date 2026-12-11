namespace BudgetApp.Infrastructure.Services;

/// <summary>
/// Provides access to details about the authenticated user.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Gets the current authenticated user's identifier.
    /// </summary>
    string UserId { get; }

    /// <summary>
    /// Gets the current authenticated user's email address.
    /// </summary>
    string Email { get; }
}

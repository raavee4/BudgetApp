namespace BudgetApp.Models;

/// <summary>
/// Represents a budget alert generated for a user.
/// </summary>
public class BudgetAlerts
{
    /// <summary>
    /// Gets or sets the alert identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the related user identifier.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the alert message.
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets when the alert was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the alert has been read.
    /// </summary>
    public bool IsRead { get; set; }

    /// <summary>
    /// Gets or sets the related user.
    /// </summary>
    public ApplicationUser ApplicationUser { get; set; }
}

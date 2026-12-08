namespace BudgetApp.Models;

/// <summary>
/// Represents a savings goal for a user.
/// </summary>
public class SavingGoal
{
    /// <summary>
    /// Gets or sets the goal identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the owning user identifier.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the goal name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the target amount.
    /// </summary>
    public decimal TargetAmount { get; set; }

    /// <summary>
    /// Gets or sets the currently saved amount.
    /// </summary>
    public decimal CurrentAmount { get; set; }

    /// <summary>
    /// Gets or sets the optional target date.
    /// </summary>
    public DateTime? TargetDate { get; set; }

    /// <summary>
    /// Gets or sets the owning user.
    /// </summary>
    public ApplicationUser User { get; set; }
}

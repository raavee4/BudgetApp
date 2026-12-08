namespace BudgetApp.Models;

/// <summary>
/// Represents a recurring monthly expense.
/// </summary>
public class RecurringExpense
{
    /// <summary>
    /// Gets or sets the recurring expense identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the related user identifier.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the recurring expense name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the recurring amount.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Gets or sets the day of month for this expense.
    /// </summary>
    public int DayOfMonth { get; set; }

    /// <summary>
    /// Gets or sets the category identifier.
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Gets or sets the related category.
    /// </summary>
    public Category Category { get; set; }

    /// <summary>
    /// Gets or sets the related user.
    /// </summary>
    public ApplicationUser ApplicationUser { get; set; }
}

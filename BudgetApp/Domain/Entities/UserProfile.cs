using BudgetApp.Models.Enums;

namespace BudgetApp.Models;

/// <summary>
/// Represents a user's budgeting profile preferences.
/// </summary>
public class UserProfile
{
    /// <summary>
    /// Gets or sets the profile identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the related user identifier.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the user's monthly income.
    /// </summary>
    public decimal? MonthlyIncome { get; set; }

    /// <summary>
    /// Gets or sets the user's age.
    /// </summary>
    public int? Age { get; set; }

    /// <summary>
    /// Gets or sets the user's savings preference.
    /// </summary>
    public SavingPreference SavingPreference { get; set; }

    /// <summary>
    /// Gets or sets the preferred budget frequency.
    /// </summary>
    public BudgetFrequency BudgetFrequency { get; set; }

    /// <summary>
    /// Gets or sets the preferred report frequency.
    /// </summary>
    public ReportFrequency ReportFrequency { get; set; }

    /// <summary>
    /// Gets or sets the related user.
    /// </summary>
    public ApplicationUser User { get; set; }
}

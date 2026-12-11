namespace BudgetApp.Models;

/// <summary>
/// Represents a financial transaction tied to a statement and category.
/// </summary>
public class FinancialTransaction
{
    /// <summary>
    /// Gets or sets the transaction identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the owning user identifier.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the related statement identifier.
    /// </summary>
    public int StatementId { get; set; }

    /// <summary>
    /// Gets or sets the related category identifier.
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Gets or sets the date of the transaction.
    /// </summary>
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// Gets or sets the transaction description.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the transaction amount.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the transaction was entered manually.
    /// </summary>
    public bool IsManuallyEntered { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the transaction has been reviewed.
    /// </summary>
    public bool IsReviewed { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the transaction requires review.
    /// </summary>
    public bool RequiresReview { get; set; }

    /// <summary>
    /// Gets or sets the AI confidence score for categorization.
    /// </summary>
    public decimal? AiConfidenceScore { get; set; }

    /// <summary>
    /// Gets or sets the related statement.
    /// </summary>
    public Statement Statement { get; set; }

    /// <summary>
    /// Gets or sets the related category.
    /// </summary>
    public Category Category { get; set; }

    /// <summary>
    /// Gets or sets the owning user.
    /// </summary>
    public ApplicationUser User { get; set; }
}

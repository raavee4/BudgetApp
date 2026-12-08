using BudgetApp.Models.Enums;

namespace BudgetApp.Models;

/// <summary>
/// Represents an uploaded financial statement.
/// </summary>
public class Statement
{
    /// <summary>
    /// Gets or sets the statement identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the owning user identifier.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the user-defined statement alias.
    /// </summary>
    public string StatementAlias { get; set; }

    /// <summary>
    /// Gets or sets the original uploaded file name.
    /// </summary>
    public string OriginalFileName { get; set; }

    /// <summary>
    /// Gets or sets when the statement was uploaded.
    /// </summary>
    public DateTime UploadedAt { get; set; }

    /// <summary>
    /// Gets or sets the statement processing status.
    /// </summary>
    public StatementStatus StatementStatus { get; set; }

    /// <summary>
    /// Gets or sets the transactions contained in this statement.
    /// </summary>
    public ICollection<FinancialTransaction> FinancialTransactions { get; set; } = new List<FinancialTransaction>();

    /// <summary>
    /// Gets or sets the owning user.
    /// </summary>
    public ApplicationUser User { get; set; }
}

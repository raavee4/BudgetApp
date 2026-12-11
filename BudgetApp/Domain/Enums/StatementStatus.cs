namespace BudgetApp.Models.Enums;

/// <summary>
/// Represents the processing state of an uploaded statement.
/// </summary>
public enum StatementStatus
{
    /// <summary>
    /// Statement has been uploaded.
    /// </summary>
    Uploaded = 1,

    /// <summary>
    /// Statement is currently being processed.
    /// </summary>
    Processing = 2,

    /// <summary>
    /// Statement processing completed successfully.
    /// </summary>
    Completed = 3,

    /// <summary>
    /// Statement processing failed.
    /// </summary>
    Failed = 4
}

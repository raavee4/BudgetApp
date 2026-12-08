namespace BudgetApp.Models.Enums;

/// <summary>
/// Defines supported reporting intervals.
/// </summary>
public enum ReportFrequency
{
    /// <summary>
    /// Reports are generated weekly.
    /// </summary>
    Weekly = 1,

    /// <summary>
    /// Reports are generated every two weeks.
    /// </summary>
    BiWeekly = 2,

    /// <summary>
    /// Reports are generated monthly.
    /// </summary>
    Monthly = 3
}

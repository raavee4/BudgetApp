using BudgetApp.Models.Enums;

namespace BudgetApp.Features.Profile;

/// <summary>
/// Represents profile details for the authenticated user.
/// </summary>
/// <param name="MonthlyIncome">User monthly income.</param>
/// <param name="Age">User age.</param>
/// <param name="BudgetFrequency">Selected budget frequency.</param>
/// <param name="ReportFrequency">Selected report frequency.</param>
/// <param name="SavingPreference">Selected saving preference.</param>
public record GetProfileResponse(
    decimal? MonthlyIncome,
    int? Age,
    BudgetFrequency BudgetFrequency,
    ReportFrequency ReportFrequency,
    SavingPreference SavingPreference
    );

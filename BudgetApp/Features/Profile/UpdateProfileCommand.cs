using BudgetApp.Models.Enums;

using MediatR;

namespace BudgetApp.Features.Profile;

/// <summary>
/// Represents a request to update the authenticated user's profile.
/// </summary>
/// <param name="MonthlyIncome">User monthly income.</param>
/// <param name="Age">User age.</param>
/// <param name="BudgetFrequency">Selected budget frequency.</param>
/// <param name="ReportFrequency">Selected report frequency.</param>
/// <param name="SavingPreference">Selected saving preference.</param>
public record UpdateProfileCommand(
    decimal? MonthlyIncome,
    int? Age,
    BudgetFrequency BudgetFrequency,
    ReportFrequency ReportFrequency,
    SavingPreference SavingPreference
    ) : IRequest<UpdateProfileResponse>;

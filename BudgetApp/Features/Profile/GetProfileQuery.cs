using MediatR;

namespace BudgetApp.Features.Profile;

/// <summary>
/// Represents a request to retrieve the authenticated user's profile.
/// </summary>
public record GetProfileQuery() : IRequest<GetProfileResponse>;

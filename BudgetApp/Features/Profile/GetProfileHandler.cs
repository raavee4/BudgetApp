using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Infrastructure.Services;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Features.Profile;

/// <summary>
/// Handles retrieval of the current user's profile.
/// </summary>
public class GetProfileHandler : IRequestHandler<GetProfileQuery, GetProfileResponse>
{
    private readonly AppDbContext _context;
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetProfileHandler"/> class.
    /// </summary>
    /// <param name="context">Application database context.</param>
    /// <param name="userService">Current user service.</param>
    public GetProfileHandler(AppDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    /// <summary>
    /// Retrieves the authenticated user's profile.
    /// </summary>
    /// <param name="query">Profile query request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The profile response.</returns>
    public async Task<GetProfileResponse> Handle(GetProfileQuery query, CancellationToken cancellationToken)
    {
        var profile = await _context.UserProfiles.FirstOrDefaultAsync(x => x.UserId == _userService.UserId, cancellationToken);

        if (profile is null)
        {
            throw new AppException
            (
                "Profile not found.",
                StatusCodes.Status404NotFound
            );
        }

        return new GetProfileResponse(profile.MonthlyIncome, profile.Age, profile.BudgetFrequency, profile.ReportFrequency, profile.SavingPreference);
    }
}

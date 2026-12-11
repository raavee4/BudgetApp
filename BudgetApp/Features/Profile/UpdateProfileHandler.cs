using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Infrastructure.Services;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Features.Profile;

/// <summary>
/// Handles updates to the current user's profile.
/// </summary>
public class UpdateProfileHandler : IRequestHandler<UpdateProfileCommand, UpdateProfileResponse>
{
    private readonly AppDbContext _context;
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateProfileHandler"/> class.
    /// </summary>
    /// <param name="context">Application database context.</param>
    /// <param name="userService">Current user service.</param>
    public UpdateProfileHandler(AppDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    /// <summary>
    /// Updates the authenticated user's profile values.
    /// </summary>
    /// <param name="request">Update profile command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated profile values.</returns>
    public async Task<UpdateProfileResponse> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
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

        profile.MonthlyIncome = request.MonthlyIncome;
        profile.Age = request.Age;
        profile.BudgetFrequency = request.BudgetFrequency;
        profile.ReportFrequency = request.ReportFrequency;
        profile.SavingPreference = request.SavingPreference;

        await _context.SaveChangesAsync(cancellationToken);

        return new UpdateProfileResponse(
            profile.MonthlyIncome,
            profile.Age,
            profile.BudgetFrequency,
            profile.ReportFrequency,
            profile.SavingPreference);
    }
}

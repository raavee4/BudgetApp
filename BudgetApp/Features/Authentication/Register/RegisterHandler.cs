using BudgetApp.Common.Exceptions;
using BudgetApp.Data;
using BudgetApp.Models;
using BudgetApp.Models.Enums;

using MediatR;

using Microsoft.AspNetCore.Identity;

namespace BudgetApp.Features.Authentication.Register;

/// <summary>
/// Handles user registration and initial profile creation.
/// </summary>
public class RegisterHandler : IRequestHandler<RegisterCommand, RegisterResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="RegisterHandler"/> class.
    /// </summary>
    /// <param name="userManager">ASP.NET Core identity user manager.</param>
    /// <param name="context">Application database context.</param>
    public RegisterHandler(
        UserManager<ApplicationUser> userManager,
        AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    /// <summary>
    /// Creates a new user and default profile in a transaction.
    /// </summary>
    /// <param name="request">Registration request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Registered user details.</returns>
    public async Task<RegisterResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            FirstName = request.FirstName,
            LastName = request.LastName
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                var message = string.Join("", result.Errors.Select(x => x.Description));
                throw new AppException(message, StatusCodes.Status400BadRequest);
            }

            var profile = new UserProfile
            {
                UserId = user.Id,
                BudgetFrequency = BudgetFrequency.BiWeekly,
                ReportFrequency = ReportFrequency.Monthly,
                SavingPreference = SavingPreference.Normal
            };

            _context.UserProfiles.Add(profile);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new RegisterResponse(user.Id, user.Email!);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

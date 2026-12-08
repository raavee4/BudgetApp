using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetApp.Features.Profile;

/// <summary>
/// Exposes endpoints for retrieving and updating the authenticated user's profile.
/// </summary>
[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProfileController"/> class.
    /// </summary>
    /// <param name="mediator">Mediator for command/query dispatch.</param>
    public ProfileController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves the authenticated user's profile.
    /// </summary>
    /// <returns>Profile details.</returns>
    [HttpGet]
    public async Task<ActionResult<GetProfileResponse>> GetUserProfile()
    {
        var result = await _mediator.Send(new GetProfileQuery());
        return Ok(result);
    }

    /// <summary>
    /// Updates the authenticated user's profile.
    /// </summary>
    /// <param name="command">Profile update request.</param>
    /// <returns>Updated profile details.</returns>
    [HttpPut]
    public async Task<ActionResult<UpdateProfileResponse>> UpdateUserProfile([FromBody] UpdateProfileCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(result);
    }
}

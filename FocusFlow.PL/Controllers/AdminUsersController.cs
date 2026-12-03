namespace FocusFlow.PL.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[EnableRateLimiting("admin")]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUsers;

    public AdminUsersController(IAdminUserService adminUsers)
    {
        _adminUsers = adminUsers;
    }

    [HttpPost("{id:int}/promote")]
    public async Task<IActionResult> Promote(int id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.PromoteAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/demote")]
    public async Task<IActionResult> Demote(int id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.DemoteAsync(User.GetUserId(), id, cancellationToken));
}

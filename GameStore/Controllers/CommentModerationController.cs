using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/comments")]
public class CommentModerationController(ICommentEngine commentEngine) : ControllerBase
{
    private readonly ICommentEngine _commentEngine = commentEngine;

    [Authorize(Policy = "CanManageComments")]
    [HttpGet("ban/durations")]
    public async Task<ActionResult<List<string>>> GetBanDurationsAsync(
        CancellationToken cancellationToken = default)
    {
        var durations = await _commentEngine.GetBanDurationsAsync(cancellationToken);
        return Ok(durations);
    }

    [Authorize(Policy = "CanManageComments")]
    [HttpPost("ban")]
    public async Task<IActionResult> BanUserAsync(
        [FromBody] BanUserRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var dto = new BanUserDto
        {
            User = request.User,
            Duration = request.Duration,
        };

        await _commentEngine.BanUserAsync(dto, cancellationToken);
        return Ok();
    }
}
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/games/{key}/comments")]
public class GameCommentQueriesController(ICommentReadService commentReadService) : ControllerBase
{
    private readonly ICommentReadService _commentReadService = commentReadService;

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<CommentDto>>> GetCommentsByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var comments = await _commentReadService.GetCommentsByGameKeyAsync(key, cancellationToken);
        return Ok(comments);
    }
}
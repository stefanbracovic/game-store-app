using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/games/{key}/comments")]
public class GameCommentCommandsController(ICommentEngine commentEngine) : ControllerBase
{
    private readonly ICommentEngine _commentEngine = commentEngine;

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> AddCommentAsync(
        string key,
        [FromBody] AddCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(request.ParentId))
        {
            if (!Guid.TryParse(request.ParentId, out var parsedParentId))
            {
                return BadRequest("ParentId must be a valid GUID.");
            }

            parentId = parsedParentId;
        }

        var authorName = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(authorName))
        {
            return Unauthorized("Unable to resolve commenter identity.");
        }

        var dto = new AddCommentDto
        {
            Name = authorName,
            Body = request.Comment.Body,
            ParentId = parentId,
            Action = request.Action,
        };

        await _commentEngine.AddCommentAsync(key, dto, cancellationToken);
        return Ok();
    }

    [Authorize(Policy = "CanManageComments")]
    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> DeleteCommentAsync(
        string key,
        Guid commentId)
    {
        await _commentEngine.DeleteCommentAsync(key, commentId);
        return Ok();
    }

    [Authorize(Policy = "CanManageComments")]
    [HttpPut("{commentId:guid}")]
    public async Task<IActionResult> UpdateCommentAsync(
        string key,
        Guid commentId,
        [FromBody] UpdateCommentRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await _commentEngine.UpdateCommentAsync(key, commentId, request.Body);
        return Ok();
    }
}
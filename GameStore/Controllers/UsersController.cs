using System.Security.Claims;
using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(IUserEngine userEngine) : ControllerBase
{
    private readonly IUserEngine _userEngine = userEngine;

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        var result = await _userEngine.LoginAsync(request);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("access")]
    public async Task<ActionResult<AccessResponseDto>> CheckAccess([FromBody] AccessRequestDto request)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var result = await _userEngine.CheckAccessAsync(userId, request);
        return Ok(result);
    }

    [Authorize(Policy = "CanManageUsers")]
    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> GetAll()
    {
        var users = await _userEngine.GetUsersAsync();
        return Ok(users);
    }

    [Authorize(Policy = "CanManageUsers")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserDto>> GetById(Guid id)
    {
        var user = await _userEngine.GetUserByIdAsync(id);

        return user is null ? (ActionResult<UserDto>)NotFound() : (ActionResult<UserDto>)Ok(user);
    }

    [Authorize(Policy = "CanManageUsers")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequestDto request)
    {
        await _userEngine.CreateUserAsync(request);
        return StatusCode(StatusCodes.Status201Created);
    }

    [Authorize(Policy = "CanManageUsers")]
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateUserRequestDto request)
    {
        await _userEngine.UpdateUserAsync(request);
        return NoContent();
    }

    [Authorize(Policy = "CanManageUsers")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _userEngine.DeleteUserAsync(id);
        return NoContent();
    }

    [Authorize(Policy = "CanManageUsers")]
    [HttpGet("{id:guid}/roles")]
    public async Task<ActionResult<List<RoleDto>>> GetRoles(Guid id)
    {
        var roles = await _userEngine.GetUserRolesAsync(id);
        return Ok(roles);
    }
}
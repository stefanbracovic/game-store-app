using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/roles")]
public class RolesController(IRoleEngine roleEngine) : ControllerBase
{
    private readonly IRoleEngine _roleEngine = roleEngine;

    [Authorize(Policy = "CanViewRoles")]
    [HttpGet]
    public async Task<ActionResult<List<RoleDto>>> GetAllAsync()
    {
        var roles = await _roleEngine.GetAllAsync();
        return Ok(roles);
    }

    [Authorize(Policy = "CanViewRoles")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RoleDto>> GetByIdAsync(Guid id)
    {
        var role = await _roleEngine.GetByIdAsync(id);

        return role is null ? (ActionResult<RoleDto>)NotFound() : (ActionResult<RoleDto>)Ok(role);
    }

    [Authorize(Policy = "CanManageRoles")]
    [HttpPost]
    public async Task<ActionResult<RoleDto>> CreateAsync([FromBody] CreateRoleRequestDto dto)
    {
        var role = await _roleEngine.CreateAsync(dto);

        return Created($"/api/roles/{role.Id}", role);
    }

    [Authorize(Policy = "CanManageRoles")]
    [HttpPut]
    public async Task<ActionResult<RoleDto>> UpdateAsync([FromBody] UpdateRoleRequestDto dto)
    {
        var role = await _roleEngine.UpdateAsync(dto);

        return Ok(role);
    }

    [Authorize(Policy = "CanManageRoles")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        await _roleEngine.DeleteAsync(id);

        return NoContent();
    }

    [Authorize(Policy = "CanViewRoles")]
    [HttpGet("permissions")]
    public async Task<ActionResult<List<string>>> GetPermissionsAsync()
    {
        return Ok(await _roleEngine.GetPermissionsAsync());
    }

    [Authorize(Policy = "CanViewRoles")]
    [HttpGet("{id:guid}/permissions")]
    public async Task<ActionResult<List<string>>> GetRolePermissionsAsync(Guid id)
    {
        return Ok(await _roleEngine.GetPermissionsByRoleIdAsync(id));
    }
}
using FridayHelp.Api.Dtos;
using FridayHelp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridayHelp.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly IRoleService _roles;
    private readonly ICertificationService _certifications;

    public RolesController(IRoleService roles, ICertificationService certifications)
    {
        _roles = roles;
        _certifications = certifications;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> List([FromQuery] string? search)
    {
        return Ok(await _roles.ListAsync(search));
    }

    [HttpPost]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<RoleDto>> Create([FromBody] RoleRequest request)
    {
        var created = await _roles.CreateAsync(request);
        return CreatedAtAction(nameof(List), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<RoleDto>> Update(int id, [FromBody] RoleRequest request)
    {
        return Ok(await _roles.UpdateAsync(id, request));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "parent")]
    public async Task<IActionResult> Delete(int id)
    {
        await _roles.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet("{id:int}/members")]
    public async Task<ActionResult<IReadOnlyList<MemberRoleDto>>> Members(int id)
    {
        return Ok(await _certifications.GetByRoleAsync(id));
    }
}

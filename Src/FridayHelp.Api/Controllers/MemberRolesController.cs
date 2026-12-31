using FridayHelp.Api.Dtos;
using FridayHelp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridayHelp.Api.Controllers;

[ApiController]
[Route("api/member-roles")]
[Authorize]
public class MemberRolesController : ControllerBase
{
    private readonly ICertificationService _certifications;

    public MemberRolesController(ICertificationService certifications)
    {
        _certifications = certifications;
    }

    [HttpPost]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<MemberRoleDto>> Create([FromBody] MemberRoleRequest request)
    {
        var created = await _certifications.CertifyAsync(request);
        return Created($"/api/member-roles/{created.MemberId}/{created.RoleId}", created);
    }

    [HttpDelete("{memberId:int}/{roleId:int}")]
    [Authorize(Roles = "parent")]
    public async Task<IActionResult> Delete(int memberId, int roleId)
    {
        await _certifications.RevokeAsync(memberId, roleId);
        return NoContent();
    }
}

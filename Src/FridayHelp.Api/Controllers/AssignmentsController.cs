using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FridayHelp.Api.Dtos;
using FridayHelp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridayHelp.Api.Controllers;

[ApiController]
[Route("api/assignments")]
[Authorize]
public class AssignmentsController : ControllerBase
{
    private readonly IAssignmentService _assignments;

    public AssignmentsController(IAssignmentService assignments)
    {
        _assignments = assignments;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AssignmentDto>>> List(
        [FromQuery] int? slotId,
        [FromQuery] int? memberId)
    {
        return Ok(await _assignments.ListAsync(slotId, memberId));
    }

    [HttpGet("eligibility")]
    public async Task<ActionResult<IReadOnlyList<EligibilityDto>>> Eligibility([FromQuery] int slotId)
    {
        return Ok(await _assignments.GetEligibilityAsync(slotId));
    }

    [HttpPost]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<AssignmentDto>> Create([FromBody] AssignmentRequest request)
    {
        var assignedBy = GetMemberId();
        var created = await _assignments.CreateAsync(request, assignedBy);
        return Created($"/api/assignments/{created.Id}", created);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "parent")]
    public async Task<IActionResult> Delete(int id)
    {
        await _assignments.DeleteAsync(id);
        return NoContent();
    }

    private int GetMemberId()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.Parse(sub!);
    }
}

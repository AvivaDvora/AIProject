using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FridayHelp.Api.Dtos;
using FridayHelp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridayHelp.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly IAssignmentService _assignments;

    public MeController(IAssignmentService assignments)
    {
        _assignments = assignments;
    }

    [HttpGet("assignments")]
    public async Task<ActionResult<IReadOnlyList<AssignmentDto>>> MyAssignments()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Ok(await _assignments.GetByMemberAsync(int.Parse(sub!)));
    }
}

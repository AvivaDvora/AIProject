using FridayHelp.Api.Dtos;
using FridayHelp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridayHelp.Api.Controllers;

[ApiController]
[Route("api/members")]
[Authorize]
public class MembersController : ControllerBase
{
    private readonly IMemberService _members;

    public MembersController(IMemberService members)
    {
        _members = members;
    }

    [HttpGet]
    public async Task<ActionResult<MemberListResponse>> List(
        [FromQuery] string? search,
        [FromQuery] string? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return Ok(await _members.ListAsync(search, type, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MemberDto>> Get(int id)
    {
        return Ok(await _members.GetAsync(id));
    }

    [HttpPost]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<MemberCreatedDto>> Create([FromBody] MemberRequest request)
    {
        var created = await _members.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<MemberDto>> Update(int id, [FromBody] MemberRequest request)
    {
        return Ok(await _members.UpdateAsync(id, request));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "parent")]
    public async Task<IActionResult> Delete(int id)
    {
        await _members.DeleteAsync(id);
        return NoContent();
    }
}

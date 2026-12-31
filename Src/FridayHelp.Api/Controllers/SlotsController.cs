using FridayHelp.Api.Dtos;
using FridayHelp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FridayHelp.Api.Controllers;

[ApiController]
[Route("api/slots")]
[Authorize]
public class SlotsController : ControllerBase
{
    private readonly ISlotService _slots;

    public SlotsController(ISlotService slots)
    {
        _slots = slots;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> List(
        [FromQuery] DateOnly? date,
        [FromQuery] int? roleId,
        [FromQuery] bool onlyMissing = false)
    {
        return Ok(await _slots.ListAsync(date, roleId, onlyMissing));
    }

    [HttpPost]
    [Authorize(Roles = "parent")]
    public async Task<ActionResult<SlotDto>> Create([FromBody] SlotRequest request)
    {
        var created = await _slots.CreateAsync(request);
        return CreatedAtAction(nameof(List), new { id = created.Id }, created);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "parent")]
    public async Task<IActionResult> Delete(int id)
    {
        await _slots.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet("coverage")]
    public async Task<ActionResult<IReadOnlyList<CoverageDto>>> Coverage([FromQuery] DateOnly? date)
    {
        return Ok(await _slots.CoverageAsync(date));
    }
}

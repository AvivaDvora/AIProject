using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;
using FridayHelp.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FridayHelp.Api.Services;

public interface ISlotService
{
    Task<IReadOnlyList<SlotDto>> ListAsync(DateOnly? date, int? roleId, bool onlyMissing);
    Task<SlotDto> CreateAsync(SlotRequest request);
    Task DeleteAsync(int id);
    Task<IReadOnlyList<CoverageDto>> CoverageAsync(DateOnly? date);
}

public class SlotService : ISlotService
{
    private readonly AppDbContext _db;

    public SlotService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SlotDto>> ListAsync(DateOnly? date, int? roleId, bool onlyMissing)
    {
        var query = _db.FridaySlots
            .AsNoTracking()
            .Include(s => s.Role)
            .Include(s => s.Assignments)
                .ThenInclude(a => a.Member)
            .AsQueryable();

        if (date.HasValue) query = query.Where(s => s.SlotDate == date.Value);
        if (roleId.HasValue) query = query.Where(s => s.RoleId == roleId.Value);

        var slots = await query
            .OrderBy(s => s.SlotDate)
            .ThenBy(s => s.StartTime)
            .ThenBy(s => s.Id)
            .ToListAsync();

        var result = slots.Select(ToDto).ToList();

        if (onlyMissing)
        {
            result = result.Where(s => s.AssignedCount < s.MinPeopleRequired).ToList();
        }

        return result;
    }

    public async Task<SlotDto> CreateAsync(SlotRequest request)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId)
            ?? throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["roleId"] = new[] { "התפקيد לא נמצא" } });

        var entity = new FridaySlot
        {
            SlotDate = request.SlotDate,
            StartTime = TimeOnly.Parse(request.StartTime),
            EndTime = TimeOnly.Parse(request.EndTime),
            RoleId = request.RoleId
        };

        _db.FridaySlots.Add(entity);
        await _db.SaveChangesAsync();

        entity.Role = role;
        return ToDto(entity);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.FridaySlots.FirstOrDefaultAsync(s => s.Id == id)
            ?? throw ApiException.NotFound("SLOT_NOT_FOUND", "המשבצת לא נמצאה");

        var hasAssignments = await _db.Assignments.AnyAsync(a => a.SlotId == id);
        if (hasAssignments)
        {
            throw ApiException.Conflict("SLOT_HAS_ASSIGNMENTS", "לא ניתן למחוק משבצת שיש לה שיבוצים");
        }

        _db.FridaySlots.Remove(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<CoverageDto>> CoverageAsync(DateOnly? date)
    {
        var query = _db.FridaySlots
            .AsNoTracking()
            .Include(s => s.Role)
            .Include(s => s.Assignments)
            .AsQueryable();

        if (date.HasValue) query = query.Where(s => s.SlotDate == date.Value);

        var slots = await query
            .OrderBy(s => s.SlotDate)
            .ThenBy(s => s.StartTime)
            .ToListAsync();

        return slots.Select(s =>
        {
            var required = s.Role.MinPeopleRequired;
            var assigned = s.Assignments.Count;
            var missing = Math.Max(0, required - assigned);
            var percent = required == 0 ? 100 : (int)Math.Round(assigned * 100.0 / required);
            return new CoverageDto(
                s.Id, s.Role.Name, s.StartTime.ToString("HH:mm"), s.EndTime.ToString("HH:mm"),
                required, assigned, missing, Math.Min(percent, 100));
        }).ToList();
    }

    private static SlotDto ToDto(FridaySlot s)
    {
        var members = s.Assignments
            .OrderBy(a => a.Id)
            .Select(a => new AssignedMemberDto(a.Id, a.MemberId, a.Member?.FullName ?? string.Empty))
            .ToList();

        return new SlotDto(
            s.Id, s.SlotDate, s.StartTime.ToString("HH:mm"), s.EndTime.ToString("HH:mm"),
            s.RoleId, s.Role?.Name ?? string.Empty, s.Role?.MinPeopleRequired ?? 0,
            members.Count, members);
    }
}

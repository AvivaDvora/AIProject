using System.Data;
using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;
using FridayHelp.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FridayHelp.Api.Services;

public interface IAssignmentService
{
    Task<IReadOnlyList<AssignmentDto>> ListAsync(int? slotId, int? memberId);
    Task<AssignmentDto> CreateAsync(AssignmentRequest request, int assignedBy);
    Task DeleteAsync(int id);
    Task<IReadOnlyList<AssignmentDto>> GetByMemberAsync(int memberId);
    Task<IReadOnlyList<EligibilityDto>> GetEligibilityAsync(int slotId);
}

public class AssignmentService : IAssignmentService
{
    private readonly AppDbContext _db;
    private readonly IEligibilityService _eligibility;

    public AssignmentService(AppDbContext db, IEligibilityService eligibility)
    {
        _db = db;
        _eligibility = eligibility;
    }

    public async Task<IReadOnlyList<AssignmentDto>> ListAsync(int? slotId, int? memberId)
    {
        var query = _db.Assignments
            .AsNoTracking()
            .Include(a => a.Slot).ThenInclude(s => s.Role)
            .Include(a => a.Member)
            .AsQueryable();

        if (slotId.HasValue) query = query.Where(a => a.SlotId == slotId.Value);
        if (memberId.HasValue) query = query.Where(a => a.MemberId == memberId.Value);

        var rows = await query
            .OrderBy(a => a.Slot.SlotDate)
            .ThenBy(a => a.Slot.StartTime)
            .ThenBy(a => a.Id)
            .ToListAsync();

        return rows.Select(ToDto).ToList();
    }

    /// <summary>
    /// The core business rule. All three checks and the INSERT run in one
    /// SERIALIZABLE transaction, so concurrent requests cannot both pass.
    /// </summary>
    public async Task<AssignmentDto> CreateAsync(AssignmentRequest request, int assignedBy)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var slot = await _db.FridaySlots
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.Id == request.SlotId);

        if (slot is null)
        {
            throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["slotId"] = new[] { "המשבצת לא נמצאה" } });
        }

        var member = await _db.HouseholdMembers
            .FirstOrDefaultAsync(m => m.Id == request.MemberId);

        if (member is null)
        {
            throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["memberId"] = new[] { "האדם לא נמצא" } });
        }

        // Duplicate assignment to the same slot.
        var alreadyAssigned = await _db.Assignments
            .AnyAsync(a => a.SlotId == request.SlotId && a.MemberId == request.MemberId);
        if (alreadyAssigned)
        {
            throw ApiException.Conflict("ALREADY_ASSIGNED", "האדם כבר משובץ למשבצת זו");
        }

        var certification = await _db.MemberRoles
            .FirstOrDefaultAsync(mr => mr.MemberId == member.Id && mr.RoleId == slot.RoleId);

        var existingSlots = await _db.FridaySlots
            .AsNoTracking()
            .Where(s => s.SlotDate == slot.SlotDate &&
                        _db.Assignments.Any(a => a.SlotId == s.Id && a.MemberId == member.Id))
            .ToListAsync();

        var result = _eligibility.CheckAll(member, slot.Role, slot, certification, existingSlots);
        if (!result.IsEligible)
        {
            // 409 — nothing is written.
            throw ApiException.Conflict(result.Code!, result.Message!, result.Details);
        }

        var entity = new Assignment
        {
            SlotId = slot.Id,
            MemberId = member.Id,
            AssignedBy = assignedBy,
            CreatedAt = DateTime.UtcNow
        };

        _db.Assignments.Add(entity);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        entity.Slot = slot;
        entity.Member = member;
        return ToDto(entity);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Assignments.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw ApiException.NotFound("ASSIGNMENT_NOT_FOUND", "השיבוץ לא נמצא");

        _db.Assignments.Remove(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetByMemberAsync(int memberId)
    {
        var query = _db.Assignments
            .AsNoTracking()
            .Include(a => a.Slot).ThenInclude(s => s.Role)
            .Include(a => a.Member)
            .Where(a => a.MemberId == memberId);

        var rows = await query
            .OrderBy(a => a.Slot.SlotDate)
            .ThenBy(a => a.Slot.StartTime)
            .ToListAsync();

        return rows.Select(ToDto).ToList();
    }

    /// <summary>
    /// For the assignment form: every member with a verdict for the given slot.
    /// </summary>
    public async Task<IReadOnlyList<EligibilityDto>> GetEligibilityAsync(int slotId)
    {
        var slot = await _db.FridaySlots
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.Id == slotId)
            ?? throw ApiException.NotFound("SLOT_NOT_FOUND", "המשבצת לא נמצאה");

        var members = await _db.HouseholdMembers
            .AsNoTracking()
            .Where(m => m.MemberType == "child" && m.IsActive)
            .OrderBy(m => m.FullName)
            .ToListAsync();

        var certifications = await _db.MemberRoles
            .AsNoTracking()
            .Where(mr => mr.RoleId == slot.RoleId)
            .ToListAsync();

        var assignedIds = await _db.Assignments
            .AsNoTracking()
            .Where(a => a.SlotId == slotId)
            .Select(a => a.MemberId)
            .ToListAsync();

        var daySlots = await _db.FridaySlots
            .AsNoTracking()
            .Where(s => s.SlotDate == slot.SlotDate)
            .ToListAsync();

        var dayAssignments = await _db.Assignments
            .AsNoTracking()
            .Where(a => daySlots.Select(s => s.Id).Contains(a.SlotId))
            .ToListAsync();

        var result = new List<EligibilityDto>();

        foreach (var member in members)
        {
            if (assignedIds.Contains(member.Id))
            {
                result.Add(new EligibilityDto(member.Id, member.FullName, false,
                    "ALREADY_ASSIGNED", "כבר משובץ למשבצת זו"));
                continue;
            }

            var cert = certifications.FirstOrDefault(c => c.MemberId == member.Id);
            var memberSlots = daySlots
                .Where(s => dayAssignments.Any(a => a.SlotId == s.Id && a.MemberId == member.Id))
                .ToList();

            var verdict = _eligibility.CheckAll(member, slot.Role, slot, cert, memberSlots);
            result.Add(new EligibilityDto(member.Id, member.FullName, verdict.IsEligible,
                verdict.Code, verdict.Message));
        }

        return result;
    }

    private static AssignmentDto ToDto(Assignment a) => new(
        a.Id,
        a.SlotId,
        a.Slot.SlotDate,
        a.Slot.StartTime.ToString("HH:mm"),
        a.Slot.EndTime.ToString("HH:mm"),
        a.Slot.RoleId,
        a.Slot.Role.Name,
        a.MemberId,
        a.Member.FullName,
        a.AssignedBy,
        a.CreatedAt);
}

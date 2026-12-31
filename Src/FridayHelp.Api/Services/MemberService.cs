using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;
using FridayHelp.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FridayHelp.Api.Services;

public interface IMemberService
{
    Task<MemberListResponse> ListAsync(string? search, string? type, int page, int pageSize);
    Task<MemberDto> GetAsync(int id);
    Task<MemberCreatedDto> CreateAsync(MemberRequest request);
    Task<MemberDto> UpdateAsync(int id, MemberRequest request);
    Task DeleteAsync(int id);
}

public class MemberService : IMemberService
{
    private const int WorkFactor = 12;
    private const int MaxPageSize = 100;

    private readonly AppDbContext _db;

    public MemberService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<MemberListResponse> ListAsync(string? search, string? type, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxPageSize);

        var query = _db.HouseholdMembers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m => m.FullName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(m => m.MemberType == type);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(m => m.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MemberDto(m.Id, m.FullName, m.BirthYear, m.MemberType, m.IsActive))
            .ToListAsync();

        return new MemberListResponse(items, total, page, pageSize);
    }

    public async Task<MemberDto> GetAsync(int id)
    {
        var member = await _db.HouseholdMembers.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id)
            ?? throw ApiException.NotFound("MEMBER_NOT_FOUND", "האדם לא נמצא");

        return new MemberDto(member.Id, member.FullName, member.BirthYear, member.MemberType, member.IsActive);
    }

    public async Task<MemberCreatedDto> CreateAsync(MemberRequest request)
    {
        var password = request.Password ?? string.Empty;
        var passwordErrors = AuthService.ValidatePasswordPolicy(password, request.FullName);
        if (passwordErrors.Count > 0)
        {
            throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["password"] = passwordErrors.ToArray() });
        }

        var entity = new HouseholdMember
        {
            FullName = request.FullName.Trim(),
            BirthYear = request.BirthYear,
            MemberType = request.MemberType,
            IsActive = request.IsActive ?? true,
            Password = BCrypt.Net.BCrypt.HashPassword(password, WorkFactor)
        };

        _db.HouseholdMembers.Add(entity);
        await _db.SaveChangesAsync();

        // The temporary password is returned exactly once, in the creation response.
        return new MemberCreatedDto(entity.Id, entity.FullName, entity.BirthYear, entity.MemberType, entity.IsActive, password);
    }

    public async Task<MemberDto> UpdateAsync(int id, MemberRequest request)
    {
        var entity = await _db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == id)
            ?? throw ApiException.NotFound("MEMBER_NOT_FOUND", "האדם לא נמצא");

        entity.FullName = request.FullName.Trim();
        entity.BirthYear = request.BirthYear;
        entity.MemberType = request.MemberType;
        if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value;

        if (!string.IsNullOrEmpty(request.Password))
        {
            var passwordErrors = AuthService.ValidatePasswordPolicy(request.Password, request.FullName);
            if (passwordErrors.Count > 0)
            {
                throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                    new Dictionary<string, string[]> { ["password"] = passwordErrors.ToArray() });
            }

            entity.Password = BCrypt.Net.BCrypt.HashPassword(request.Password, WorkFactor);
        }

        await _db.SaveChangesAsync();
        return new MemberDto(entity.Id, entity.FullName, entity.BirthYear, entity.MemberType, entity.IsActive);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == id)
            ?? throw ApiException.NotFound("MEMBER_NOT_FOUND", "האדם לא נמצא");

        var hasAssignments = await _db.Assignments.AnyAsync(a => a.MemberId == id);
        if (hasAssignments)
        {
            throw ApiException.Conflict("MEMBER_HAS_ASSIGNMENTS", "לא ניתן למחוק אדם שיש לו שיבוצים");
        }

        _db.HouseholdMembers.Remove(entity);
        await _db.SaveChangesAsync();
    }
}

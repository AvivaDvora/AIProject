using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;
using FridayHelp.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FridayHelp.Api.Services;

public interface ICertificationService
{
    /// <summary>Server-side expiry: certified_on + role.certification_valid_months.</summary>
    DateOnly CalculateExpiresOn(DateOnly certifiedOn, Role role);

    Task<IReadOnlyList<MemberRoleDto>> GetByRoleAsync(int roleId);
    Task<MemberRoleDto> CertifyAsync(MemberRoleRequest request);
    Task RevokeAsync(int memberId, int roleId);
}

public class CertificationService : ICertificationService
{
    private readonly AppDbContext _db;

    public CertificationService(AppDbContext db)
    {
        _db = db;
    }

    public DateOnly CalculateExpiresOn(DateOnly certifiedOn, Role role)
    {
        if (role.CertificationValidMonths is int months && months > 0)
        {
            return certifiedOn.AddMonths(months);
        }

        // Roles without certification: keep the CHECK (expires_on > certified_on) satisfied.
        return certifiedOn.AddDays(1);
    }

    public async Task<IReadOnlyList<MemberRoleDto>> GetByRoleAsync(int roleId)
    {
        var roleExists = await _db.Roles.AnyAsync(r => r.Id == roleId);
        if (!roleExists)
        {
            throw ApiException.NotFound("ROLE_NOT_FOUND", "התפקיד לא נמצא");
        }

        var rows = await _db.MemberRoles
            .AsNoTracking()
            .Include(mr => mr.Member)
            .Include(mr => mr.Role)
            .Where(mr => mr.RoleId == roleId)
            .OrderBy(mr => mr.ExpiresOn)
            .ToListAsync();

        return rows.Select(ToDto).ToList();
    }

    public async Task<MemberRoleDto> CertifyAsync(MemberRoleRequest request)
    {
        var member = await _db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == request.MemberId)
            ?? throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["memberId"] = new[] { "האדם לא נמצא" } });

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId)
            ?? throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["roleId"] = new[] { "התפקיד לא נמצא" } });

        var exists = await _db.MemberRoles
            .AnyAsync(mr => mr.MemberId == request.MemberId && mr.RoleId == request.RoleId);
        if (exists)
        {
            throw ApiException.Conflict("CERTIFICATION_EXISTS", "האדם כבר מוסמך לתפקיד זה");
        }

        var entity = new MemberRole
        {
            MemberId = request.MemberId,
            RoleId = request.RoleId,
            CertifiedOn = request.CertifiedOn,
            ExpiresOn = CalculateExpiresOn(request.CertifiedOn, role)
        };

        _db.MemberRoles.Add(entity);
        await _db.SaveChangesAsync();

        entity.Member = member;
        entity.Role = role;
        return ToDto(entity);
    }

    public async Task RevokeAsync(int memberId, int roleId)
    {
        var entity = await _db.MemberRoles
            .FirstOrDefaultAsync(mr => mr.MemberId == memberId && mr.RoleId == roleId);

        if (entity is null)
        {
            throw ApiException.NotFound("CERTIFICATION_NOT_FOUND", "ההסמכה לא נמצאה");
        }

        _db.MemberRoles.Remove(entity);
        await _db.SaveChangesAsync();
    }

    public static MemberRoleDto ToDto(MemberRole mr)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var status = mr.ExpiresOn < today ? "expired"
            : mr.ExpiresOn <= today.AddDays(30) ? "expiring_soon"
            : "valid";

        return new MemberRoleDto(
            mr.MemberId,
            mr.Member?.FullName ?? string.Empty,
            mr.RoleId,
            mr.Role?.Name ?? string.Empty,
            mr.CertifiedOn,
            mr.ExpiresOn,
            status);
    }
}

using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;
using FridayHelp.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FridayHelp.Api.Services;

public interface IRoleService
{
    Task<IReadOnlyList<RoleDto>> ListAsync(string? search);
    Task<RoleDto> CreateAsync(RoleRequest request);
    Task<RoleDto> UpdateAsync(int id, RoleRequest request);
    Task DeleteAsync(int id);
}

public class RoleService : IRoleService
{
    private readonly AppDbContext _db;

    public RoleService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<RoleDto>> ListAsync(string? search)
    {
        var query = _db.Roles.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.Name.Contains(term));
        }

        var roles = await query.OrderBy(r => r.Id).ToListAsync();
        return roles.Select(ToDto).ToList();
    }

    public async Task<RoleDto> CreateAsync(RoleRequest request)
    {
        var name = request.Name.Trim();
        var exists = await _db.Roles.AnyAsync(r => r.Name == name);
        if (exists)
        {
            throw ApiException.Conflict("ROLE_NAME_EXISTS", "שם התפקיד כבר קיים");
        }

        var entity = new Role
        {
            Name = name,
            MinAge = request.MinAge,
            MaxAge = request.MaxAge,
            MinPeopleRequired = request.MinPeopleRequired,
            RequiresCertification = request.RequiresCertification,
            CertificationValidMonths = request.CertificationValidMonths
        };

        _db.Roles.Add(entity);
        await _db.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task<RoleDto> UpdateAsync(int id, RoleRequest request)
    {
        var entity = await _db.Roles.FirstOrDefaultAsync(r => r.Id == id)
            ?? throw ApiException.NotFound("ROLE_NOT_FOUND", "התפקיד לא נמצא");

        var name = request.Name.Trim();
        var nameTaken = await _db.Roles.AnyAsync(r => r.Id != id && r.Name == name);
        if (nameTaken)
        {
            throw ApiException.Conflict("ROLE_NAME_EXISTS", "שם התפקיד כבר קיים");
        }

        entity.Name = name;
        entity.MinAge = request.MinAge;
        entity.MaxAge = request.MaxAge;
        entity.MinPeopleRequired = request.MinPeopleRequired;
        entity.RequiresCertification = request.RequiresCertification;
        entity.CertificationValidMonths = request.CertificationValidMonths;

        await _db.SaveChangesAsync();
        return ToDto(entity);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Roles.FirstOrDefaultAsync(r => r.Id == id)
            ?? throw ApiException.NotFound("ROLE_NOT_FOUND", "התפקיד לא נמצא");

        var hasSlots = await _db.FridaySlots.AnyAsync(s => s.RoleId == id);
        var hasCertifications = await _db.MemberRoles.AnyAsync(mr => mr.RoleId == id);
        if (hasSlots || hasCertifications)
        {
            throw ApiException.Conflict("ROLE_IN_USE", "לא ניתן למחוק תפקיד שיש לו משבצות או הסמכות");
        }

        _db.Roles.Remove(entity);
        await _db.SaveChangesAsync();
    }

    private static RoleDto ToDto(Role r) => new(
        r.Id, r.Name, r.MinAge, r.MaxAge, r.MinPeopleRequired,
        r.RequiresCertification, r.CertificationValidMonths);
}

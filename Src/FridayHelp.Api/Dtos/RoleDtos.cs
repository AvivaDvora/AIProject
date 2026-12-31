namespace FridayHelp.Api.Dtos;

public record RoleDto(
    int Id,
    string Name,
    int MinAge,
    int? MaxAge,
    int MinPeopleRequired,
    bool RequiresCertification,
    int? CertificationValidMonths);

public record RoleRequest(
    string Name,
    int MinAge,
    int? MaxAge,
    int MinPeopleRequired,
    bool RequiresCertification,
    int? CertificationValidMonths);

public record MemberRoleDto(
    int MemberId,
    string MemberName,
    int RoleId,
    string RoleName,
    DateOnly CertifiedOn,
    DateOnly ExpiresOn,
    string Status);

public record MemberRoleRequest(int MemberId, int RoleId, DateOnly CertifiedOn);

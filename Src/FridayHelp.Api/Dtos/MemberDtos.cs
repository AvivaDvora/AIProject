namespace FridayHelp.Api.Dtos;

public record MemberDto(
    int Id,
    string FullName,
    int BirthYear,
    string MemberType,
    bool IsActive);

public record MemberCreatedDto(
    int Id,
    string FullName,
    int BirthYear,
    string MemberType,
    bool IsActive,
    string TemporaryPassword);

public record MemberRequest(
    string FullName,
    int BirthYear,
    string MemberType,
    string? Password,
    bool? IsActive);

public record MemberListResponse(
    IReadOnlyList<MemberDto> Items,
    int Total,
    int Page,
    int PageSize);

namespace FridayHelp.Api.Dtos;

public record SlotDto(
    int Id,
    DateOnly SlotDate,
    string StartTime,
    string EndTime,
    int RoleId,
    string RoleName,
    int MinPeopleRequired,
    int AssignedCount,
    IReadOnlyList<AssignedMemberDto> AssignedMembers);

public record AssignedMemberDto(int AssignmentId, int MemberId, string MemberName);

public record SlotRequest(
    DateOnly SlotDate,
    string StartTime,
    string EndTime,
    int RoleId);

public record CoverageDto(
    int SlotId,
    string RoleName,
    string StartTime,
    string EndTime,
    int Required,
    int Assigned,
    int Missing,
    int CoveragePercent);

namespace FridayHelp.Api.Dtos;

public record AssignmentDto(
    int Id,
    int SlotId,
    DateOnly SlotDate,
    string StartTime,
    string EndTime,
    int RoleId,
    string RoleName,
    int MemberId,
    string MemberName,
    int AssignedBy,
    DateTime CreatedAt);

public record AssignmentRequest(int SlotId, int MemberId);

public record EligibilityDto(
    int MemberId,
    string MemberName,
    bool Eligible,
    string? ReasonCode,
    string? Reason);

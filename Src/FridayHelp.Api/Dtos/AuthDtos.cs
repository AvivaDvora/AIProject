namespace FridayHelp.Api.Dtos;

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, DateTime ExpiresAt, UserInfo User);

public record UserInfo(int MemberId, string FullName, string MemberType);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

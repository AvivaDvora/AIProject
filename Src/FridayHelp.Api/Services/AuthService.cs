using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FridayHelp.Api.Dtos;
using FridayHelp.Api.Middleware;
using FridayHelp.Api.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FridayHelp.Api.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<LoginResponse> GuestLoginAsync();
    Task ChangePasswordAsync(int memberId, ChangePasswordRequest request);
    Task<UserInfo> GetMeAsync(int memberId);
}

public class AuthService : IAuthService
{
    private const int WorkFactor = 12;
    private const int TokenMinutes = 60;

    // A dummy hash used to equalize response time when the username does not exist.
    private static readonly string DummyHash =
        BCrypt.Net.BCrypt.HashPassword("dummy-password-for-timing", WorkFactor);

    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var username = request.Username?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        var member = await _db.HouseholdMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.FullName == username);

        if (member is null)
        {
            // Timing equalization: verify against a dummy hash anyway.
            BCrypt.Net.BCrypt.Verify(password, DummyHash);
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "שם משתמש או סיסמה שגויים");
        }

        if (!BCrypt.Net.BCrypt.Verify(password, member.Password))
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "שם משתמש או סיסמה שגויים");
        }

        if (!member.IsActive)
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "שם משתמש או סיסמה שגויים");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(TokenMinutes);
        var token = CreateToken(member, expiresAt);

        return new LoginResponse(
            token,
            expiresAt,
            new UserInfo(member.Id, member.FullName, member.MemberType));
    }

    /// <summary>
    /// Default read-only guest account: a child with no password and no
    /// write permissions. The client uses it to show the day board.
    /// </summary>
    public async Task<LoginResponse> GuestLoginAsync()
    {
        var guest = await _db.HouseholdMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MemberType == "child" && m.IsActive);

        if (guest is null)
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "אין חשבון אורח זמין");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(TokenMinutes);
        var token = CreateToken(guest, expiresAt);

        return new LoginResponse(
            token,
            expiresAt,
            new UserInfo(guest.Id, guest.FullName, guest.MemberType));
    }

    public async Task ChangePasswordAsync(int memberId, ChangePasswordRequest request)
    {
        var member = await _db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member is null)
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "המשתמש אינו קיים");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword ?? string.Empty, member.Password))
        {
            throw ApiException.BadRequest("WRONG_CURRENT_PASSWORD", "הסיסמה הנוכחית שגויה");
        }

        var newPassword = request.NewPassword ?? string.Empty;
        var errors = ValidatePasswordPolicy(newPassword, member.FullName);
        if (errors.Count > 0)
        {
            throw ApiException.BadRequest("VALIDATION_ERROR", "שגיאות ולידציה",
                new Dictionary<string, string[]> { ["newPassword"] = errors.ToArray() });
        }

        member.Password = BCrypt.Net.BCrypt.HashPassword(newPassword, WorkFactor);
        await _db.SaveChangesAsync();
    }

    public async Task<UserInfo> GetMeAsync(int memberId)
    {
        var member = await _db.HouseholdMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member is null)
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "המשתמש אינו קיים");
        }

        return new UserInfo(member.Id, member.FullName, member.MemberType);
    }

    private string CreateToken(Models.HouseholdMember member, DateTime expiresAt)
    {
        var key = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured");
        var issuer = _config["Jwt:Issuer"];
        var audience = _config["Jwt:Audience"];

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, member.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, member.FullName),
            new Claim("role", member.MemberType),
            new Claim(ClaimTypes.Role, member.MemberType)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static List<string> ValidatePasswordPolicy(string password, string username)
    {
        var errors = new List<string>();

        if (password.Length < 8 || password.Length > 72)
        {
            errors.Add("הסיסמה חייבת להיות באורך 8–72 תווים");
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            errors.Add("הסיסמה חייבת להכיל לפחות אות אחת וספרה אחת");
        }

        if (!string.IsNullOrWhiteSpace(username) &&
            password.Contains(username, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("הסיסמה אינה יכולה להכיל את שם המשתמש");
        }

        return errors;
    }
}

namespace FridayHelp.Api.Models;

public class MemberRole
{
    public int MemberId { get; set; }
    public int RoleId { get; set; }
    public DateOnly CertifiedOn { get; set; }
    public DateOnly ExpiresOn { get; set; }

    public HouseholdMember Member { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

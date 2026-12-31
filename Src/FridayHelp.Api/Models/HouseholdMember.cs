namespace FridayHelp.Api.Models;

public class HouseholdMember
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int BirthYear { get; set; }
    public string MemberType { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string Password { get; set; } = string.Empty;

    public ICollection<MemberRole> MemberRoles { get; set; } = new List<MemberRole>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
}

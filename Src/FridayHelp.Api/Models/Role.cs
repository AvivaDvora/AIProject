namespace FridayHelp.Api.Models;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MinAge { get; set; }
    public int? MaxAge { get; set; }
    public int MinPeopleRequired { get; set; }
    public bool RequiresCertification { get; set; }
    public int? CertificationValidMonths { get; set; }

    public ICollection<MemberRole> MemberRoles { get; set; } = new List<MemberRole>();
    public ICollection<FridaySlot> Slots { get; set; } = new List<FridaySlot>();
}

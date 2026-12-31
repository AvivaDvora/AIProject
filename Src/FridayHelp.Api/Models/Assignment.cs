namespace FridayHelp.Api.Models;

public class Assignment
{
    public int Id { get; set; }
    public int SlotId { get; set; }
    public int MemberId { get; set; }
    public int AssignedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public FridaySlot Slot { get; set; } = null!;
    public HouseholdMember Member { get; set; } = null!;
    public HouseholdMember AssignedByMember { get; set; } = null!;
}

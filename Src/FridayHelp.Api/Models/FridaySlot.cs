namespace FridayHelp.Api.Models;

public class FridaySlot
{
    public int Id { get; set; }
    public DateOnly SlotDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
}

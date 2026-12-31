using System.ComponentModel;
using FridayHelp.McpServer.Data;
using FridayHelp.McpServer.Models;
using ModelContextProtocol.Server;

namespace FridayHelp.McpServer.Tools;

[McpServerToolType]
public sealed class BusinessTools
{
    private readonly SqlRepository _repository;

    public BusinessTools(SqlRepository repository) => _repository = repository;

    [McpServerTool]
    [Description("מחזיר את מצב הכיסוי של כל משבצות העזרה בתאריך נתון: נדרש, משובצים, חסרים ואחוז כיסוי.")]
    public async Task<IReadOnlyList<SlotCoverage>> get_slot_coverage(
        [Description("תאריך בפורמט YYYY-MM-DD.")] string slot_date)
    {
        if (!DateOnly.TryParseExact(slot_date, "yyyy-MM-dd", out var date))
            throw new ArgumentException("תאריך חייב להיות בפורמט YYYY-MM-DD", nameof(slot_date));
        return await _repository.GetSlotCoverageAsync(date);
    }

    [McpServerTool]
    [Description("מחזיר לכל ילד האם הוא מתאים לתפקיד בתאריך נתון לפי גיל, קיום הסמכה ותוקף ההסמכה.")]
    public async Task<IReadOnlyList<EligibleChild>> get_eligible_children(
        [Description("מזהה התפקיד.")] int role_id,
        [Description("תאריך המשבצת בפורמט YYYY-MM-DD.")] string slot_date)
    {
        if (role_id <= 0) throw new ArgumentException("מזהה תפקיד חייב להיות חיובי", nameof(role_id));
        if (!DateOnly.TryParseExact(slot_date, "yyyy-MM-dd", out var date))
            throw new ArgumentException("תאריך חייב להיות בפורמט YYYY-MM-DD", nameof(slot_date));
        return await _repository.GetEligibleChildrenAsync(role_id, date);
    }
}

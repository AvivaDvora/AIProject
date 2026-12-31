using System.ComponentModel;
using FridayHelp.McpServer.Data;
using FridayHelp.McpServer.Models;
using ModelContextProtocol.Server;

namespace FridayHelp.McpServer.Tools;

[McpServerToolType]
public sealed class SchemaTools
{
    private readonly SqlRepository _repository;

    public SchemaTools(SqlRepository repository) => _repository = repository;

    [McpServerTool]
    [Description("מחזיר את רשימת חמש הטבלאות הזמינות לצפייה במערכת שיבוצי העזרה. השתמש בכלי זה קודם כדי לדעת אילו טבלאות קיימות.")]
    public IReadOnlyList<TableInfo> list_tables() => AllowedTables.Tables.Select(t => new TableInfo(t)).ToList();

    [McpServerTool]
    [Description("מחזיר את מבנה הטבלה: עמודות, סוגים, מפתחות ראשיים וקשרים לטבלאות אחרות. העמודה password אינה מוחזרת.")]
    public async Task<TableDescription> describe_table(
        [Description("שם הטבלה; חייב להיות אחד מהשמות שמוחזרים על ידי list_tables.")] string table_name)
    {
        var columns = await _repository.DescribeAsync(table_name);
        return new TableDescription(AllowedTables.Normalize(table_name), columns);
    }
}

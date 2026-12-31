using System.ComponentModel;
using FridayHelp.McpServer.Data;
using FridayHelp.McpServer.Models;
using ModelContextProtocol.Server;

namespace FridayHelp.McpServer.Tools;

[McpServerToolType]
public sealed class DataTools
{
    private readonly SqlRepository _repository;

    public DataTools(SqlRepository repository) => _repository = repository;

    [McpServerTool]
    [Description("מחזיר שורות מהטבלה המבוקשת בעמודים. עד 100 שורות בכל קריאה. עמודות רגישות אינן מוחזרות.")]
    public async Task<TableRows> get_rows(
        [Description("שם הטבלה; חייב להיות מהרשימה המותרת.")] string table_name,
        [Description("מספר עמוד, מתחיל מ-1.")] int page = 1,
        [Description("מספר שורות בעמוד, 1 עד 100.")] int page_size = 20)
    {
        return await _repository.GetRowsAsync(table_name, page, page_size);
    }
}

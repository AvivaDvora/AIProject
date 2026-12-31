namespace FridayHelp.McpServer.Data;

public static class AllowedTables
{
    public static readonly IReadOnlyList<string> Tables =
        new[] { "household_members", "roles", "member_roles", "friday_slots", "assignments" };

    public static readonly IReadOnlySet<string> BlockedColumns =
        new HashSet<string>(new[] { "password" }, StringComparer.OrdinalIgnoreCase);

    public static bool IsAllowed(string? tableName) =>
        tableName is not null && Tables.Any(t => t.Equals(tableName, StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string tableName) =>
        Tables.First(t => t.Equals(tableName, StringComparison.OrdinalIgnoreCase));
}

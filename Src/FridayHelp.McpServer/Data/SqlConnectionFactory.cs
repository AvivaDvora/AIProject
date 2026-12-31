using Microsoft.Data.SqlClient;

namespace FridayHelp.McpServer.Data;

public sealed class SqlConnectionFactory
{
    public SqlConnection CreateConnection()
    {
        var connectionString = Environment.GetEnvironmentVariable("MCP__ConnectionString")
            ?? throw new InvalidOperationException("MCP__ConnectionString is not configured.");
        return new SqlConnection(connectionString);
    }
}

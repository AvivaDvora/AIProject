using Microsoft.Data.SqlClient;

namespace FridayHelp.McpServer.Data;

public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory()
    {
        _connectionString = Environment.GetEnvironmentVariable("MCP__ConnectionString")
            ?? throw new InvalidOperationException("MCP__ConnectionString is not configured.");
    }

    public SqlConnection CreateConnection() => new(_connectionString);
}

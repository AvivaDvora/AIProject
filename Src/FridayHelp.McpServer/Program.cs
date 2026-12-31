using FridayHelp.McpServer.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args.Length == 2 && args[0] == "--setup-readonly")
{
    await SetupReadOnlyLoginAsync(args[1]);
    Console.Error.WriteLine("MCP read-only SQL login is ready.");
    return;
}

if (args.Length == 2 && args[0] == "--verify-readonly")
{
    await VerifyReadOnlyLoginAsync(args[1]);
    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddSingleton<SqlRepository>();
builder.Services.AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly();
await builder.Build().RunAsync();

static async Task SetupReadOnlyLoginAsync(string password)
{
    await using var master = new SqlConnection("Server=(localdb)\\MSSQLLocalDB;Database=master;Integrated Security=True;TrustServerCertificate=True");
    await master.OpenAsync();

    var safePassword = password.Replace("'", "''");
    await using (var command = master.CreateCommand())
    {
        command.CommandText = $@"
IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name=N'mcp_reader')
    ALTER LOGIN mcp_reader WITH PASSWORD=N'{safePassword}', CHECK_POLICY=ON;
ELSE
    CREATE LOGIN mcp_reader WITH PASSWORD=N'{safePassword}', CHECK_POLICY=ON;";
        await command.ExecuteNonQueryAsync();
    }

    await using var db = new SqlConnection("Server=(localdb)\\MSSQLLocalDB;Database=FridayHelp;Integrated Security=True;TrustServerCertificate=True");
    await db.OpenAsync();
    await using var dbCommand = db.CreateCommand();
    dbCommand.CommandText = @"
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name=N'mcp_reader') DROP USER mcp_reader;
CREATE USER mcp_reader FOR LOGIN mcp_reader;
GRANT SELECT ON dbo.household_members TO mcp_reader;
GRANT SELECT ON dbo.roles TO mcp_reader;
GRANT SELECT ON dbo.member_roles TO mcp_reader;
GRANT SELECT ON dbo.friday_slots TO mcp_reader;
GRANT SELECT ON dbo.assignments TO mcp_reader;
DENY INSERT, UPDATE, DELETE ON SCHEMA::dbo TO mcp_reader;";
    await dbCommand.ExecuteNonQueryAsync();
}

static async Task VerifyReadOnlyLoginAsync(string password)
{
    var connectionString = $"Server=(localdb)\\MSSQLLocalDB;Database=FridayHelp;User Id=mcp_reader;Password={password};TrustServerCertificate=True";
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    // Attempt to select data
    await using (var command = connection.CreateCommand())
    {
        command.CommandText = "SELECT COUNT(*) FROM dbo.household_members;";
        try
        {
            var count = (int)await command.ExecuteScalarAsync();
            Console.WriteLine($"Read-only login can select data. Count: {count}");
        }
        catch
        {
            Console.WriteLine("Read-only login cannot select data.");
        }
    }

    // Attempt to update data
    await using (var command = connection.CreateCommand())
    {
        command.CommandText = "UPDATE dbo.household_members SET first_name = 'Test' WHERE household_id = 1;";
        try
        {
            await command.ExecuteNonQueryAsync();
            Console.WriteLine("Read-only login can update data.");
        }
        catch
        {
            Console.WriteLine("Read-only login cannot update data.");
        }
    }

    // Attempt to delete data
    await using (var command = connection.CreateCommand())
    {
        command.CommandText = "DELETE FROM dbo.household_members WHERE household_id = 1;";
        try
        {
            await command.ExecuteNonQueryAsync();
            Console.WriteLine("Read-only login can delete data.");
        }
        catch
        {
            Console.WriteLine("Read-only login cannot delete data.");
        }
    }
}

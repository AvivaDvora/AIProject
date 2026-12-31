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

if (args.Length == 2 && args[0] == "--verify-tools")
{
    await VerifyToolsAsync(args[1]);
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

    await using (var command = connection.CreateCommand())
    {
        command.CommandText = "SELECT COUNT(*) FROM dbo.household_members;";
        var count = (int)(await command.ExecuteScalarAsync())!;
        Console.WriteLine($"SELECT: OK ({count} rows)");
    }

    await using (var command = connection.CreateCommand())
    {
        command.CommandText = "UPDATE dbo.household_members SET full_name=N'x' WHERE id=1;";
        try
        {
            await command.ExecuteNonQueryAsync();
            Console.WriteLine("UPDATE: unexpected success");
        }
        catch (SqlException)
        {
            Console.WriteLine("UPDATE: failed as required");
        }
    }

    await using (var command = connection.CreateCommand())
    {
        command.CommandText = "DELETE FROM dbo.household_members WHERE id=1;";
        try
        {
            await command.ExecuteNonQueryAsync();
            Console.WriteLine("DELETE: unexpected success");
        }
        catch (SqlException)
        {
            Console.WriteLine("DELETE: failed as required");
        }
    }
}

static async Task VerifyToolsAsync(string password)
{
    Environment.SetEnvironmentVariable("MCP__ConnectionString", $"Server=(localdb)\\MSSQLLocalDB;Database=FridayHelp;User Id=mcp_reader;Password={password};TrustServerCertificate=True");

    Console.WriteLine("list_tables: " + string.Join(", ", AllowedTables.Tables));

    var repository = new SqlRepository(new SqlConnectionFactory());

    var columns = await repository.DescribeAsync("household_members");
    Console.WriteLine($"describe_table: {columns.Count} columns, password present={columns.Any(c => c.Name.Equals("password", StringComparison.OrdinalIgnoreCase))}");

    var rows = await repository.GetRowsAsync("household_members", 1, 150);
    Console.WriteLine($"get_rows: pageSize={rows.PageSize}, rows={rows.Rows.Count}, total={rows.Total}, password present={rows.Rows.Any(r => r.ContainsKey("password"))}");

    try
    {
        await repository.GetRowsAsync("users", 1, 20);
        Console.WriteLine("invalid_table: unexpected success");
    }
    catch (ArgumentException)
    {
        Console.WriteLine("invalid_table: rejected");
    }

    await using var connection = new SqlConnection(Environment.GetEnvironmentVariable("MCP__ConnectionString"));
    await connection.OpenAsync();
    await using var dateCommand = connection.CreateCommand();
    dateCommand.CommandText = "SELECT TOP 1 slot_date FROM dbo.friday_slots ORDER BY slot_date;";
    var slotDate = DateOnly.FromDateTime((DateTime)(await dateCommand.ExecuteScalarAsync())!);

    var coverage = await repository.GetSlotCoverageAsync(slotDate);
    Console.WriteLine($"get_slot_coverage: date={slotDate:yyyy-MM-dd}, rows={coverage.Count}");

    await using var roleCommand = connection.CreateCommand();
    roleCommand.CommandText = "SELECT TOP 1 id FROM dbo.roles ORDER BY id;";
    var roleId = (int)(await roleCommand.ExecuteScalarAsync())!;

    var eligible = await repository.GetEligibleChildrenAsync(roleId, slotDate);
    Console.WriteLine($"get_eligible_children: roleId={roleId}, rows={eligible.Count}");
}

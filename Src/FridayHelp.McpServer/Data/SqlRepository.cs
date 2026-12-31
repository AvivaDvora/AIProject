using System.Globalization;
using FridayHelp.McpServer.Models;
using Microsoft.Data.SqlClient;

namespace FridayHelp.McpServer.Data;

public sealed class SqlRepository
{
    private readonly SqlConnectionFactory _connections;

    public SqlRepository(SqlConnectionFactory connections) => _connections = connections;

    public async Task<IReadOnlyList<ColumnInfo>> DescribeAsync(string tableName)
    {
        if (!AllowedTables.IsAllowed(tableName)) throw new ArgumentException("שם הטבלה אינו ברשימת הטבלאות המותרות", nameof(tableName));
        var normalized = AllowedTables.Normalize(tableName);

        await using var connection = _connections.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT c.name, ty.name, c.is_nullable,
       CONVERT(bit, CASE WHEN pk.column_id IS NULL THEN 0 ELSE 1 END),
       STRING_AGG(ISNULL(fk.referenced_table + '.' + fk.referenced_column, ''), ',') WITHIN GROUP (ORDER BY fk.referenced_column)
FROM sys.columns c
JOIN sys.tables t ON t.object_id=c.object_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id
LEFT JOIN sys.index_columns pk ON pk.object_id=c.object_id AND pk.column_id=c.column_id AND pk.index_id=1
LEFT JOIN (
    SELECT fc.parent_object_id, fc.parent_column_id, rt.name AS referenced_table, rc.name AS referenced_column
    FROM sys.foreign_key_columns fc
    JOIN sys.tables rt ON rt.object_id=fc.referenced_object_id
    JOIN sys.columns rc ON rc.object_id=fc.referenced_object_id AND rc.column_id=fc.referenced_column_id
) fk ON fk.parent_object_id=c.object_id AND fk.parent_column_id=c.column_id
WHERE t.name=@tableName
GROUP BY c.column_id,c.name,ty.name,c.is_nullable,pk.column_id
ORDER BY c.column_id;";
        command.Parameters.Add(new SqlParameter("@tableName", System.Data.SqlDbType.NVarChar, 128) { Value = normalized });

        var rows = new List<ColumnInfo>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var name = reader.GetString(0);
            if (AllowedTables.BlockedColumns.Contains(name)) continue;
            var foreignKeys = reader.IsDBNull(4) ? Array.Empty<string>() : reader.GetString(4).Split(',', StringSplitOptions.RemoveEmptyEntries);
            rows.Add(new ColumnInfo(name, reader.GetString(1), reader.GetBoolean(2), reader.GetBoolean(3), foreignKeys));
        }
        return rows;
    }

    public async Task<TableRows> GetRowsAsync(string tableName, int page, int pageSize)
    {
        if (!AllowedTables.IsAllowed(tableName)) throw new ArgumentException("שם הטבלה אינו ברשימת הטבלאות המותרות", nameof(tableName));
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var normalized = AllowedTables.Normalize(tableName);

        await using var connection = _connections.CreateConnection();
        await connection.OpenAsync();

        await using var countCommand = connection.CreateCommand();
        countCommand.CommandText = $"SELECT COUNT(*) FROM dbo.{normalized};";
        var total = Convert.ToInt32(await countCommand.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

        await using var command = connection.CreateCommand();
        command.CommandText = $@"
SELECT TOP (@pageSize) * FROM (
    SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS _row_number, *
    FROM dbo.{normalized}
) q
WHERE _row_number > (@page - 1) * @pageSize
ORDER BY _row_number;";
        command.Parameters.Add(new SqlParameter("@page", System.Data.SqlDbType.Int) { Value = page });
        command.Parameters.Add(new SqlParameter("@pageSize", System.Data.SqlDbType.Int) { Value = pageSize });

        var result = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync();
        var blocked = AllowedTables.BlockedColumns;
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 1; i < reader.FieldCount; i++)
            {
                var name = reader.GetName(i);
                if (blocked.Contains(name) || name.Equals("_row_number", StringComparison.OrdinalIgnoreCase)) continue;
                row[name] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            result.Add(row);
        }
        return new TableRows(result, total, page, pageSize);
    }

    public async Task<IReadOnlyList<SlotCoverage>> GetSlotCoverageAsync(DateOnly slotDate)
    {
        await using var connection = _connections.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT s.id, r.name, CONVERT(varchar(5), s.start_time), CONVERT(varchar(5), s.end_time), r.min_people_required,
       COUNT(a.id) AS assigned_count
FROM dbo.friday_slots s
JOIN dbo.roles r ON r.id=s.role_id
LEFT JOIN dbo.assignments a ON a.slot_id=s.id
WHERE s.slot_date=@slotDate
GROUP BY s.id,r.name,s.start_time,s.end_time,r.min_people_required
ORDER BY s.start_time,s.id;";
        command.Parameters.Add(new SqlParameter("@slotDate", System.Data.SqlDbType.Date) { Value = slotDate.ToDateTime(TimeOnly.MinValue) });

        var result = new List<SlotCoverage>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var required = reader.GetInt32(4);
            var assigned = reader.GetInt32(5);
            var missing = Math.Max(0, required - assigned);
            var percent = required == 0 ? 0 : Math.Round((decimal)assigned / required * 100, 2);
            result.Add(new SlotCoverage(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), required, assigned, missing, percent));
        }
        return result;
    }

    public async Task<IReadOnlyList<EligibleChild>> GetEligibleChildrenAsync(int roleId, DateOnly slotDate)
    {
        await using var connection = _connections.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT m.id,m.full_name,m.birth_year,r.min_age,r.max_age,r.requires_certification,
       mr.certified_on,mr.expires_on
FROM dbo.household_members m
CROSS JOIN dbo.roles r
LEFT JOIN dbo.member_roles mr ON mr.member_id=m.id AND mr.role_id=r.id
WHERE m.member_type='child' AND m.is_active=1 AND r.id=@roleId
ORDER BY m.full_name;";
        command.Parameters.Add(new SqlParameter("@roleId", System.Data.SqlDbType.Int) { Value = roleId });

        var result = new List<EligibleChild>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var birthYear = reader.GetInt32(2);
            var age = slotDate.Year - birthYear;
            var minAge = reader.GetInt32(3);
            var maxAge = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4);
            var requiresCertification = reader.GetBoolean(5);
            var isCertified = !reader.IsDBNull(6);
            DateOnly? expires = null;
            if (!reader.IsDBNull(7)) expires = DateOnly.FromDateTime(reader.GetDateTime(7));
            var ageEligible = age >= minAge && (!maxAge.HasValue || age <= maxAge.Value);
            var certificationValid = !requiresCertification || (isCertified && expires.HasValue && expires.Value >= slotDate);
            result.Add(new EligibleChild(reader.GetInt32(0), reader.GetString(1), age, ageEligible, isCertified,
                expires?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), certificationValid, ageEligible && certificationValid));
        }
        return result;
    }
}

namespace FridayHelp.McpServer.Models;

public sealed record TableInfo(string Name);
public sealed record ColumnInfo(string Name, string SqlType, bool IsNullable, bool IsPrimaryKey, IReadOnlyList<string> ForeignKeys);
public sealed record TableDescription(string Name, IReadOnlyList<ColumnInfo> Columns);
public sealed record SlotCoverage(int SlotId, string RoleName, string StartTime, string EndTime, int Required, int Assigned, int Missing, decimal CoveragePercent);
public sealed record EligibleChild(int MemberId, string FullName, int AgeAtSlot, bool IsAgeEligible, bool IsCertified, string? CertificationExpiresOn, bool IsCertificationValid, bool IsEligible);
public sealed record TableRows(IReadOnlyList<Dictionary<string, object?>> Rows, int Total, int Page, int PageSize);

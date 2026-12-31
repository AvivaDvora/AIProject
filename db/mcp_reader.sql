-- ============================================================
-- FridayHelp — read-only SQL login for the MCP server
-- Run with sqlcmd -v MCP_PASSWORD="<strong-random-password>"
-- ============================================================

USE master;
GO

IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'mcp_reader')
BEGIN
    ALTER LOGIN mcp_reader WITH PASSWORD = N'$(MCP_PASSWORD)';
END
ELSE
BEGIN
    CREATE LOGIN mcp_reader WITH PASSWORD = N'$(MCP_PASSWORD)', CHECK_POLICY = ON;
END
GO

USE FridayHelp;
GO

IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'mcp_reader')
BEGIN
    DROP USER mcp_reader;
END
GO

CREATE USER mcp_reader FOR LOGIN mcp_reader;
GO

GRANT SELECT ON dbo.household_members TO mcp_reader;
GRANT SELECT ON dbo.roles TO mcp_reader;
GRANT SELECT ON dbo.member_roles TO mcp_reader;
GRANT SELECT ON dbo.friday_slots TO mcp_reader;
GRANT SELECT ON dbo.assignments TO mcp_reader;
DENY INSERT, UPDATE, DELETE ON SCHEMA::dbo TO mcp_reader;
GO

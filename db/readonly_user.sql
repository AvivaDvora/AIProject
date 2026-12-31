-- ============================================================
-- FridayHelp — read-only SQL login
-- Grants SELECT only on the five tables (no INSERT/UPDATE/DELETE).
-- ============================================================

USE FridayHelp;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'FridayHelpReader')
BEGIN
    CREATE LOGIN FridayHelpReader WITH PASSWORD = N'ReaderDemo!2026', CHECK_POLICY = OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'FridayHelpReader')
BEGIN
    CREATE USER FridayHelpReader FOR LOGIN FridayHelpReader;
END
GO

GRANT SELECT ON dbo.household_members TO FridayHelpReader;
GRANT SELECT ON dbo.roles             TO FridayHelpReader;
GRANT SELECT ON dbo.member_roles      TO FridayHelpReader;
GRANT SELECT ON dbo.friday_slots      TO FridayHelpReader;
GRANT SELECT ON dbo.assignments       TO FridayHelpReader;
GO

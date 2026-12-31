-- ============================================================
-- FridayHelp — seed data (demo only, all data is fictitious)
-- Demo password for every account: Demo1234!  (BCrypt, WorkFactor 12)
-- ============================================================

USE FridayHelp;
GO

SET NOCOUNT ON;

-- Clean slate (FK-safe order)
DELETE FROM dbo.assignments;
DELETE FROM dbo.friday_slots;
DELETE FROM dbo.member_roles;
DELETE FROM dbo.roles;
DELETE FROM dbo.household_members;
GO

DBCC CHECKIDENT ('dbo.assignments', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.friday_slots', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.friday_slots', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.roles', RESEED, 0) WITH NO_INFOMSGS;
DBCC CHECKIDENT ('dbo.household_members', RESEED, 0) WITH NO_INFOMSGS;
GO

-- ---------- household_members: 4 parents + 18 children ----------
-- birth_year is relative to 2027 so ages are 5..16.
DECLARE @hash NVARCHAR(200) = N'$2a$12$Dbc8KxnUZDaSD4pmfsv6ru4XOYjfy29RtCnA3ZE8t4xgUSvlHQAGy';

INSERT INTO dbo.household_members (full_name, birth_year, member_type, is_active, password) VALUES
(N'שם מלא 1',  1985, N'parent', 1, @hash),
(N'שם מלא 2',  1987, N'parent', 1, @hash),
(N'שם מלא 3',  1990, N'parent', 1, @hash),
(N'שם מלא 4',  1992, N'parent', 1, @hash),
(N'שם מלא 5',  2022, N'child',  1, @hash),
(N'שם מלא 6',  2021, N'child',  1, @hash),
(N'שם מלא 7',  2020, N'child',  1, @hash),
(N'שם מלא 8',  2019, N'child',  1, @hash),
(N'שם מלא 9',  2018, N'child',  1, @hash),
(N'שם מלא 10', 2017, N'child',  1, @hash),
(N'שם מלא 11', 2016, N'child',  1, @hash),
(N'שם מלא 12', 2015, N'child',  1, @hash),
(N'שם מלא 13', 2014, N'child',  1, @hash),
(N'שם מלא 14', 2013, N'child',  1, @hash),
(N'שם מלא 15', 2012, N'child',  1, @hash),
(N'שם מלא 16', 2011, N'child',  1, @hash),
(N'שם מלא 17', 2010, N'child',  1, @hash),
(N'שם מלא 18', 2009, N'child',  1, @hash),
(N'שם מלא 19', 2008, N'child',  1, @hash),
(N'שם מלא 20', 2007, N'child',  1, @hash),
(N'שם מלא 21', 2006, N'child',  1, @hash),
(N'שם מלא 22', 2005, N'child',  1, @hash);
GO

-- ---------- roles: 8 ----------
INSERT INTO dbo.roles (name, min_age, max_age, min_people_required, requires_certification, certification_valid_months) VALUES
(N'תפקיד 1',  6, NULL, 3, 0, NULL),
(N'תפקיד 2',  8, NULL, 4, 0, NULL),
(N'תפקיד 3', 10, NULL, 2, 0, NULL),
(N'תפקיד 4', 10, NULL, 3, 0, NULL),
(N'תפקיד 5', 12, NULL, 2, 1, 6),
(N'תפקיד 6', 12, NULL, 2, 1, 12),
(N'תפקיד 7', 14, NULL, 2, 1, 12),
(N'תפקיד 8', 15, NULL, 1, 1, 6);
GO

-- ---------- member_roles: ~50 rows ----------
-- 6 rows expire within 30 days, 3 rows already expired.
-- expires_on = certified_on + certification_valid_months (server-computed rule).
DECLARE @today DATE = CAST(GETDATE() AS DATE);

INSERT INTO dbo.member_roles (member_id, role_id, certified_on, expires_on) VALUES
-- role 1 (no certification required)
(5, 1, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(6, 1, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(7, 1, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(8, 1, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(9, 1, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(10, 1, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
-- role 2 (no certification required)
(7, 2, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(8, 2, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(9, 2, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(10, 2, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(11, 2, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(12, 2, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
-- role 3 (no certification required)
(9, 3, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(10, 3, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(11, 3, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(12, 3, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(13, 3, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
-- role 4 (no certification required)
(9, 4, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(10, 4, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(11, 4, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(12, 4, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(13, 4, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
(14, 4, DATEADD(MONTH, -6, @today), DATEADD(DAY, 1, DATEADD(MONTH, -6, @today))),
-- role 5 (certification 6 months) — 2 expiring within 30 days, 1 expired
(11, 5, DATEADD(MONTH, -6, @today), DATEADD(DAY, 10, @today)),
(12, 5, DATEADD(MONTH, -6, @today), DATEADD(DAY, 20, @today)),
(13, 5, DATEADD(MONTH, -6, @today), DATEADD(DAY, 90, @today)),
(14, 5, DATEADD(MONTH, -6, @today), DATEADD(DAY, 120, @today)),
(15, 5, DATEADD(MONTH, -7, @today), DATEADD(DAY, -20, @today)),
(16, 5, DATEADD(MONTH, -6, @today), DATEADD(DAY, 150, @today)),
-- role 6 (certification 12 months) — 2 expiring within 30 days, 1 expired
(11, 6, DATEADD(MONTH, -12, @today), DATEADD(DAY, 5, @today)),
(12, 6, DATEADD(MONTH, -12, @today), DATEADD(DAY, 25, @today)),
(13, 6, DATEADD(MONTH, -12, @today), DATEADD(DAY, 100, @today)),
(14, 6, DATEADD(MONTH, -12, @today), DATEADD(DAY, 200, @today)),
(15, 6, DATEADD(MONTH, -13, @today), DATEADD(DAY, -15, @today)),
(16, 6, DATEADD(MONTH, -12, @today), DATEADD(DAY, 250, @today)),
(17, 6, DATEADD(MONTH, -12, @today), DATEADD(DAY, 300, @today)),
-- role 7 (certification 12 months) — 1 expiring within 30 days, 1 expired
(15, 7, DATEADD(MONTH, -12, @today), DATEADD(DAY, 15, @today)),
(16, 7, DATEADD(MONTH, -12, @today), DATEADD(DAY, 120, @today)),
(17, 7, DATEADD(MONTH, -12, @today), DATEADD(DAY, 180, @today)),
(18, 7, DATEADD(MONTH, -12, @today), DATEADD(DAY, 240, @today)),
(19, 7, DATEADD(MONTH, -13, @today), DATEADD(DAY, -10, @today)),
(20, 7, DATEADD(MONTH, -12, @today), DATEADD(DAY, 300, @today)),
-- role 8 (certification 6 months) — 1 expiring within 30 days
(17, 8, DATEADD(MONTH, -6, @today), DATEADD(DAY, 12, @today)),
(18, 8, DATEADD(MONTH, -6, @today), DATEADD(DAY, 60, @today)),
(19, 8, DATEADD(MONTH, -6, @today), DATEADD(DAY, 90, @today)),
(20, 8, DATEADD(MONTH, -6, @today), DATEADD(DAY, 120, @today)),
(21, 8, DATEADD(MONTH, -6, @today), DATEADD(DAY, 150, @today)),
(22, 8, DATEADD(MONTH, -6, @today), DATEADD(DAY, 180, @today));
GO

-- ---------- friday_slots: 4 Fridays x 5 slots = 20 ----------
-- Next 4 Fridays relative to today.
DECLARE @today DATE = CAST(GETDATE() AS DATE);
DECLARE @f1 DATE = DATEADD(DAY, 7 - DATEPART(WEEKDAY, @today) + 1, @today); -- next Friday
DECLARE @f2 DATE = DATEADD(DAY, 7, @f1);
DECLARE @f3 DATE = DATEADD(DAY, 7, @f2);
DECLARE @f4 DATE = DATEADD(DAY, 7, @f3);

INSERT INTO dbo.friday_slots (slot_date, start_time, end_time, role_id) VALUES
(@f1, '09:00', '10:30', 1), (@f1, '09:00', '10:30', 2), (@f1, '10:30', '12:00', 3), (@f1, '10:30', '12:00', 5), (@f1, '12:00', '13:30', 7),
(@f2, '09:00', '10:30', 1), (@f2, '09:00', '10:30', 2), (@f2, '10:30', '12:00', 4), (@f2, '10:30', '12:00', 6), (@f2, '12:00', '13:30', 8),
(@f3, '09:00', '10:30', 1), (@f3, '09:00', '10:30', 2), (@f3, '10:30', '12:00', 3), (@f3, '10:30', '12:00', 5), (@f3, '12:00', '13:30', 7),
(@f4, '09:00', '10:30', 1), (@f4, '09:00', '10:30', 2), (@f4, '10:30', '12:00', 4), (@f4, '10:30', '12:00', 6), (@f4, '12:00', '13:30', 8);
GO

-- ---------- assignments: ~50 rows ----------
-- assigned_by = 1 (a parent). Includes a few rows that would be rejected
-- by the business rule (overlap / age / expired certification) for testing.
DECLARE @s1 INT = (SELECT MIN(id) FROM dbo.friday_slots);
DECLARE @s2 INT = @s1 + 1;
DECLARE @s3 INT = @s1 + 2;
DECLARE @s4 INT = @s1 + 3;
DECLARE @s5 INT = @s1 + 4;
DECLARE @s6 INT = @s1 + 5;
DECLARE @s7 INT = @s1 + 6;
DECLARE @s8 INT = @s1 + 7;
DECLARE @s9 INT = @s1 + 8;
DECLARE @s10 INT = @s1 + 9;
DECLARE @s11 INT = @s1 + 10;
DECLARE @s12 INT = @s1 + 11;
DECLARE @s13 INT = @s1 + 12;
DECLARE @s14 INT = @s1 + 13;
DECLARE @s15 INT = @s1 + 14;
DECLARE @s16 INT = @s1 + 15;
DECLARE @s17 INT = @s1 + 16;
DECLARE @s18 INT = @s1 + 17;
DECLARE @s19 INT = @s1 + 18;
DECLARE @s20 INT = @s1 + 19;

INSERT INTO dbo.assignments (slot_id, member_id, assigned_by) VALUES
-- Friday 1
(@s1, 5, 1), (@s1, 6, 1), (@s1, 7, 1),
(@s2, 8, 1), (@s2, 9, 1), (@s2, 10, 1), (@s2, 11, 1),
(@s3, 12, 1), (@s3, 13, 1),
(@s4, 11, 1), (@s4, 13, 1),
(@s5, 15, 1), (@s5, 16, 1),
-- Friday 2
(@s6, 5, 1), (@s6, 6, 1), (@s6, 7, 1),
(@s7, 8, 1), (@s7, 9, 1), (@s7, 10, 1), (@s7, 11, 1),
(@s8, 12, 1), (@s8, 13, 1), (@s8, 14, 1),
(@s9, 11, 1), (@s9, 13, 1),
(@s10, 17, 1),
-- Friday 3
(@s11, 5, 1), (@s11, 6, 1), (@s11, 7, 1),
(@s12, 8, 1), (@s12, 9, 1), (@s12, 10, 1), (@s12, 11, 1),
(@s13, 12, 1), (@s13, 13, 1),
(@s14, 12, 1), (@s14, 14, 1),
(@s15, 15, 1), (@s15, 16, 1),
-- Friday 4
(@s16, 5, 1), (@s16, 6, 1), (@s16, 7, 1),
(@s17, 8, 1), (@s17, 9, 1), (@s17, 10, 1), (@s17, 11, 1),
(@s18, 12, 1), (@s18, 13, 1), (@s18, 14, 1),
(@s19, 11, 1), (@s19, 13, 1),
(@s20, 17, 1);
GO

-- ---------- verification ----------
SELECT 'household_members' AS tbl, COUNT(*) AS cnt FROM dbo.household_members
UNION ALL SELECT 'roles', COUNT(*) FROM dbo.roles
UNION ALL SELECT 'member_roles', COUNT(*) FROM dbo.member_roles
UNION ALL SELECT 'friday_slots', COUNT(*) FROM dbo.friday_slots
UNION ALL SELECT 'assignments', COUNT(*) FROM dbo.assignments;
GO

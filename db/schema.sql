-- ============================================================
-- FridayHelp — schema
-- SQL Server (2019+ / 2022)
-- ============================================================

IF DB_ID(N'FridayHelp') IS NULL
BEGIN
    CREATE DATABASE FridayHelp;
END
GO

USE FridayHelp;
GO

-- ---------- drop existing tables (FK-safe order) ----------
IF OBJECT_ID(N'dbo.assignments', N'U') IS NOT NULL DROP TABLE dbo.assignments;
IF OBJECT_ID(N'dbo.friday_slots', N'U') IS NOT NULL DROP TABLE dbo.friday_slots;
IF OBJECT_ID(N'dbo.member_roles', N'U') IS NOT NULL DROP TABLE dbo.member_roles;
IF OBJECT_ID(N'dbo.roles', N'U') IS NOT NULL DROP TABLE dbo.roles;
IF OBJECT_ID(N'dbo.household_members', N'U') IS NOT NULL DROP TABLE dbo.household_members;
GO

-- ---------- household_members ----------
CREATE TABLE dbo.household_members
(
    id          INT IDENTITY(1,1) NOT NULL,
    full_name   NVARCHAR(100)     NOT NULL,
    birth_year  INT               NOT NULL,
    member_type NVARCHAR(10)      NOT NULL,
    is_active   BIT               NOT NULL CONSTRAINT DF_household_members_is_active DEFAULT (1),
    password    NVARCHAR(200)     NOT NULL,
    CONSTRAINT PK_household_members PRIMARY KEY (id),
    CONSTRAINT CK_household_members_birth_year CHECK (birth_year BETWEEN 1930 AND 2027),
    CONSTRAINT CK_household_members_member_type CHECK (member_type IN (N'parent', N'child'))
);
GO

-- ---------- roles ----------
CREATE TABLE dbo.roles
(
    id                         INT IDENTITY(1,1) NOT NULL,
    name                       NVARCHAR(80)      NOT NULL,
    min_age                    INT               NOT NULL,
    max_age                    INT               NULL,
    min_people_required        INT               NOT NULL,
    requires_certification     BIT               NOT NULL CONSTRAINT DF_roles_requires_certification DEFAULT (0),
    certification_valid_months INT               NULL,
    CONSTRAINT PK_roles PRIMARY KEY (id),
    CONSTRAINT UQ_roles_name UNIQUE (name),
    CONSTRAINT CK_roles_min_age CHECK (min_age >= 0),
    CONSTRAINT CK_roles_max_age CHECK (max_age IS NULL OR max_age >= min_age),
    CONSTRAINT CK_roles_min_people_required CHECK (min_people_required >= 1),
    CONSTRAINT CK_roles_certification_valid_months CHECK (certification_valid_months IS NULL OR certification_valid_months > 0)
);
GO

-- ---------- member_roles ----------
CREATE TABLE dbo.member_roles
(
    member_id    INT  NOT NULL,
    role_id      INT  NOT NULL,
    certified_on DATE NOT NULL,
    expires_on   DATE NOT NULL,
    CONSTRAINT PK_member_roles PRIMARY KEY (member_id, role_id),
    CONSTRAINT FK_member_roles_member FOREIGN KEY (member_id) REFERENCES dbo.household_members (id),
    CONSTRAINT FK_member_roles_role   FOREIGN KEY (role_id)   REFERENCES dbo.roles (id),
    CONSTRAINT CK_member_roles_expires_after_certified CHECK (expires_on > certified_on)
);
GO

-- ---------- friday_slots ----------
CREATE TABLE dbo.friday_slots
(
    id         INT IDENTITY(1,1) NOT NULL,
    slot_date  DATE              NOT NULL,
    start_time TIME(0)           NOT NULL,
    end_time   TIME(0)           NOT NULL,
    role_id    INT               NOT NULL,
    CONSTRAINT PK_friday_slots PRIMARY KEY (id),
    CONSTRAINT FK_friday_slots_role FOREIGN KEY (role_id) REFERENCES dbo.roles (id),
    CONSTRAINT CK_friday_slots_end_after_start CHECK (end_time > start_time)
);
GO

-- ---------- assignments ----------
CREATE TABLE dbo.assignments
(
    id          INT IDENTITY(1,1) NOT NULL,
    slot_id     INT               NOT NULL,
    member_id   INT               NOT NULL,
    assigned_by INT               NOT NULL,
    created_at  DATETIME2         NOT NULL CONSTRAINT DF_assignments_created_at DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_assignments PRIMARY KEY (id),
    CONSTRAINT FK_assignments_slot   FOREIGN KEY (slot_id)     REFERENCES dbo.friday_slots (id),
    CONSTRAINT FK_assignments_member FOREIGN KEY (member_id)   REFERENCES dbo.household_members (id),
    CONSTRAINT FK_assignments_assigned_by FOREIGN KEY (assigned_by) REFERENCES dbo.household_members (id),
    CONSTRAINT UQ_assignments_slot_member UNIQUE (slot_id, member_id)
);
GO

-- ---------- indexes ----------
CREATE INDEX IX_household_members_member_type ON dbo.household_members (member_type);
CREATE INDEX IX_household_members_full_name   ON dbo.household_members (full_name);
CREATE INDEX IX_member_roles_role_id          ON dbo.member_roles (role_id);
CREATE INDEX IX_friday_slots_slot_date        ON dbo.friday_slots (slot_date);
CREATE INDEX IX_friday_slots_role_id          ON dbo.friday_slots (role_id);
CREATE INDEX IX_assignments_slot_id           ON dbo.assignments (slot_id);
CREATE INDEX IX_assignments_member_id         ON dbo.assignments (member_id);
CREATE INDEX IX_assignments_assigned_by       ON dbo.assignments (assigned_by);
GO

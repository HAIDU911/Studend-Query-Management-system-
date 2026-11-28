/* =====================================================================
   SqmsDB - schema script for the Student Query Management System
   Matches the EF Core model in /Models and /Data/ApplicationDbContext.cs

   You do NOT need to run this file when you start the app: on first run
   the application creates the database (EnsureCreated) and seeds the
   administrator, demo users and sample queries from appsettings.json.

   Use this script only if you want to create the empty schema by hand
   (e.g. for the report or a viva demo). If you create the schema with
   this script, the app still seeds the data on first run because the
   Users table is empty.
   ===================================================================== */
IF DB_ID(N'SqmsDB') IS NULL CREATE DATABASE SqmsDB;
GO
USE SqmsDB;
GO

CREATE TABLE dbo.Departments (
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Departments PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Code        NVARCHAR(10)  NOT NULL,
    Description NVARCHAR(300) NULL
);
CREATE UNIQUE INDEX IX_Departments_Name ON dbo.Departments(Name);

CREATE TABLE dbo.Users (
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName       NVARCHAR(100) NOT NULL,
    Email          NVARCHAR(150) NOT NULL,
    PasswordHash   NVARCHAR(MAX) NOT NULL,          -- salted PBKDF2 hash, never plain text
    Role           NVARCHAR(20)  NOT NULL,          -- Student | Staff | Admin
    RegistrationNo NVARCHAR(30)  NULL,              -- students only
    DepartmentId   INT NULL,                        -- staff only
    IsActive       BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedOn      DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedOn DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Users_Departments FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments(Id),
    CONSTRAINT CK_Users_Role CHECK (Role IN (N'Student', N'Staff', N'Admin'))
);
CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users(Email);
CREATE UNIQUE INDEX IX_Users_RegistrationNo ON dbo.Users(RegistrationNo) WHERE RegistrationNo IS NOT NULL;
CREATE INDEX IX_Users_DepartmentId ON dbo.Users(DepartmentId);

CREATE TABLE dbo.QueryCategories (
    Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QueryCategories PRIMARY KEY,
    Name                NVARCHAR(100) NOT NULL,
    DefaultDepartmentId INT NULL,
    CONSTRAINT FK_QueryCategories_Departments FOREIGN KEY (DefaultDepartmentId) REFERENCES dbo.Departments(Id)
);
CREATE UNIQUE INDEX IX_QueryCategories_Name ON dbo.QueryCategories(Name);

CREATE TABLE dbo.Queries (
    Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Queries PRIMARY KEY,
    Title           NVARCHAR(150) NOT NULL,
    Description     NVARCHAR(600) NOT NULL,
    Status          NVARCHAR(20)  NOT NULL,         -- Submitted | Assigned | InProgress | Resolved | Closed
    Priority        INT NOT NULL,                   -- 0 Low, 1 Medium, 2 High
    CreatedOn       DATETIME2 NOT NULL,
    UpdatedOn       DATETIME2 NOT NULL,
    StudentId       INT NOT NULL,
    CategoryId      INT NOT NULL,
    DepartmentId    INT NULL,
    AssignedStaffId INT NULL,
    ReopenCount     INT NOT NULL CONSTRAINT DF_Queries_ReopenCount DEFAULT 0,
    CONSTRAINT FK_Queries_Users_Student  FOREIGN KEY (StudentId)       REFERENCES dbo.Users(Id),
    CONSTRAINT FK_Queries_Users_Staff    FOREIGN KEY (AssignedStaffId) REFERENCES dbo.Users(Id),
    CONSTRAINT FK_Queries_Categories     FOREIGN KEY (CategoryId)      REFERENCES dbo.QueryCategories(Id),
    CONSTRAINT FK_Queries_Departments    FOREIGN KEY (DepartmentId)    REFERENCES dbo.Departments(Id),
    CONSTRAINT CK_Queries_Status   CHECK (Status IN (N'Submitted', N'Assigned', N'InProgress', N'Resolved', N'Closed')),
    CONSTRAINT CK_Queries_Priority CHECK (Priority IN (0, 1, 2))
);
CREATE INDEX IX_Queries_StudentId ON dbo.Queries(StudentId);
CREATE INDEX IX_Queries_DepartmentId_Status ON dbo.Queries(DepartmentId, Status);
CREATE INDEX IX_Queries_CategoryId ON dbo.Queries(CategoryId);
CREATE INDEX IX_Queries_AssignedStaffId ON dbo.Queries(AssignedStaffId);

CREATE TABLE dbo.QueryResponses (
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QueryResponses PRIMARY KEY,
    QueryId        INT NOT NULL,
    ResponderId    INT NOT NULL,
    Message        NVARCHAR(2000) NOT NULL,
    IsInternalNote BIT NOT NULL CONSTRAINT DF_QueryResponses_IsInternalNote DEFAULT 0,
    CreatedOn      DATETIME2 NOT NULL,
    CONSTRAINT FK_QueryResponses_Queries FOREIGN KEY (QueryId)     REFERENCES dbo.Queries(Id) ON DELETE CASCADE,
    CONSTRAINT FK_QueryResponses_Users   FOREIGN KEY (ResponderId) REFERENCES dbo.Users(Id)
);
CREATE INDEX IX_QueryResponses_QueryId ON dbo.QueryResponses(QueryId);
CREATE INDEX IX_QueryResponses_ResponderId ON dbo.QueryResponses(ResponderId);
GO

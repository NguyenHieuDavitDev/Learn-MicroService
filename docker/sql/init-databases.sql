-- Một SQL Server instance, một login SA (cấu hình .env) — mỗi microservice một database riêng
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'StudentDb')
    CREATE DATABASE StudentDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ClassDb')
    CREATE DATABASE ClassDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'NotificationDb')
    CREATE DATABASE NotificationDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'UsersDb')
    CREATE DATABASE UsersDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'RolesDb')
    CREATE DATABASE RolesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'AuthDb')
    CREATE DATABASE AuthDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'UserProfilesDb')
    CREATE DATABASE UserProfilesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'PermissionsDb')
    CREATE DATABASE PermissionsDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'PositionsDb')
    CREATE DATABASE PositionsDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'DepartmentsDb')
    CREATE DATABASE DepartmentsDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'TypesDb')
    CREATE DATABASE TypesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ContractsDb')
    CREATE DATABASE ContractsDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'InsuranceDb')
    CREATE DATABASE InsuranceDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'CertificatesDb')
    CREATE DATABASE CertificatesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ExperiencesDb')
    CREATE DATABASE ExperiencesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ResearchWorksDb')
    CREATE DATABASE ResearchWorksDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'CoursesDb')
    CREATE DATABASE CoursesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ChaptersDb')
    CREATE DATABASE ChaptersDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'LessonsDb')
    CREATE DATABASE LessonsDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ArticlesDb')
    CREATE DATABASE ArticlesDb;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'QaDb')
    CREATE DATABASE QaDb;
GO

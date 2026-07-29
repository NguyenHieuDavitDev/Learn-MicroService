using Microsoft.Extensions.Configuration;

namespace Shared.Database;

/// <summary>
/// Ánh xạ microservice sang database riêng (database-per-service).
/// </summary>
public sealed record ServiceDatabase(string DefaultName, string EnvKey)
{
    public static ServiceDatabase Student { get; } = new("StudentDb", "STUDENT_DATABASE");
    public static ServiceDatabase Class { get; } = new("ClassDb", "CLASS_DATABASE");
    public static ServiceDatabase Notification { get; } = new("NotificationDb", "NOTIFICATION_DATABASE");
    public static ServiceDatabase Users { get; } = new("UsersDb", "USERS_DATABASE");
    public static ServiceDatabase Roles { get; } = new("RolesDb", "ROLES_DATABASE");
    public static ServiceDatabase Auth { get; } = new("AuthDb", "AUTH_DATABASE");
    public static ServiceDatabase UserProfiles { get; } = new("UserProfilesDb", "USERPROFILES_DATABASE");
    public static ServiceDatabase Permissions { get; } = new("PermissionsDb", "PERMISSIONS_DATABASE");
    public static ServiceDatabase Positions { get; } = new("PositionsDb", "POSITIONS_DATABASE");
    public static ServiceDatabase Departments { get; } = new("DepartmentsDb", "DEPARTMENTS_DATABASE");
    public static ServiceDatabase Types { get; } = new("TypesDb", "TYPES_DATABASE");
    public static ServiceDatabase Contracts { get; } = new("ContractsDb", "CONTRACTS_DATABASE");
    public static ServiceDatabase Insurance { get; } = new("InsuranceDb", "INSURANCE_DATABASE");
    public static ServiceDatabase Certificates { get; } = new("CertificatesDb", "CERTIFICATES_DATABASE");
    public static ServiceDatabase Experiences { get; } = new("ExperiencesDb", "EXPERIENCES_DATABASE");
    public static ServiceDatabase ResearchWorks { get; } = new("ResearchWorksDb", "RESEARCH_WORKS_DATABASE");
    public static ServiceDatabase Courses { get; } = new("CoursesDb", "COURSES_DATABASE");
    public static ServiceDatabase Chapters { get; } = new("ChaptersDb", "CHAPTERS_DATABASE");
    public static ServiceDatabase Lessons { get; } = new("LessonsDb", "LESSONS_DATABASE");
    public static ServiceDatabase Articles { get; } = new("ArticlesDb", "ARTICLES_DATABASE");
    public static ServiceDatabase Qa { get; } = new("QaDb", "QA_DATABASE");

    public string ResolveName(IConfiguration configuration) =>
        configuration[EnvKey] ?? DefaultName;
}

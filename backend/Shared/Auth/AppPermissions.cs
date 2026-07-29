namespace Shared.Auth;

/// <summary>
/// Mã permission chuẩn: RESOURCE.ACTION
/// Action: VIEW (xem), CREATE (thêm), UPDATE (sửa/cập nhật), DELETE (xóa).
/// </summary>
public static class AppPermissions
{
    public static class Actions
    {
        public const string View = "VIEW";
        public const string Create = "CREATE";
        public const string Update = "UPDATE";
        public const string Delete = "DELETE";

        public static readonly string[] All = [View, Create, Update, Delete];
    }

    public static class Resources
    {
        public const string Student = "STUDENT";
        public const string Class = "CLASS";
        public const string User = "USER";
        public const string Role = "ROLE";
        public const string Permission = "PERMISSION";
        public const string Position = "POSITION";
        public const string Department = "DEPARTMENT";
        public const string Type = "TYPE";
        public const string Contract = "CONTRACT";
        public const string Insurance = "INSURANCE";
        public const string Certificate = "CERTIFICATE";
        public const string Experience = "EXPERIENCE";
        public const string Research = "RESEARCH";
        public const string Profile = "PROFILE";
        public const string Audit = "AUDIT";
        public const string Session = "SESSION";

        public static readonly string[] All =
        [
            Student, Class, User, Role, Permission, Position, Department, Type, Contract, Insurance, Certificate, Experience, Research, Profile, Audit, Session,
        ];
    }

    public static string Code(string resource, string action) =>
        $"{resource}.{action}";

    public static IEnumerable<(string Code, string Description)> DefaultCatalog()
    {
        var resourceLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Resources.Student] = "học viên",
            [Resources.Class] = "lớp học",
            [Resources.User] = "tài khoản",
            [Resources.Role] = "vai trò",
            [Resources.Permission] = "permission",
            [Resources.Position] = "chức vụ",
            [Resources.Department] = "phòng ban",
            [Resources.Type] = "loại dữ liệu",
            [Resources.Contract] = "hợp đồng",
            [Resources.Insurance] = "bảo hiểm",
            [Resources.Certificate] = "chứng chỉ",
            [Resources.Experience] = "kinh nghiệm làm việc",
            [Resources.Research] = "công trình nghiên cứu",
            [Resources.Profile] = "hồ sơ nhân sự",
            [Resources.Audit] = "nhật ký sự kiện",
            [Resources.Session] = "phiên đăng nhập",
        };

        var actionLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Actions.View] = "Xem",
            [Actions.Create] = "Thêm",
            [Actions.Update] = "Sửa / cập nhật",
            [Actions.Delete] = "Xóa",
        };

        foreach (var resource in Resources.All)
        {
            var resourceLabel = resourceLabels[resource];
            foreach (var action in Actions.All)
            {
                var actionLabel = actionLabels[action];
                yield return (
                    Code(resource, action),
                    $"{actionLabel} {resourceLabel}");
            }
        }
    }
}

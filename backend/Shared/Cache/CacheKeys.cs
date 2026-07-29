namespace Shared.Cache;

public static class CacheKeys
{
    public static class Students
    {
        public static string Paged(int page, int pageSize, string? q = null) =>
            $"students:p:{page}:{pageSize}:q:{NormalizeQ(q)}";
        public static string ById(int id) => $"students:id:{id}";
    }

    public static class Classes
    {
        public const string All = "classes:all";
        public static string Paged(int page, int pageSize, string? q = null) =>
            $"classes:p:{page}:{pageSize}:q:{NormalizeQ(q)}";
        public static string Detail(int id) => $"classes:detail:{id}";
        public static string ExternalById(int id) => $"ext:class:{id}";
        public const string ExternalAll = "ext:classes:all";
    }

    private static string NormalizeQ(string? q) =>
        string.IsNullOrWhiteSpace(q) ? "_" : q.Trim().ToLowerInvariant();

    public static class ExternalStudents
    {
        public static string ById(int id) => $"ext:student:{id}";
        public const string All = "ext:students:all";
    }

    public static class Audit
    {
        public static string Recent(int limit) => $"audit:recent:{limit}";
    }
}

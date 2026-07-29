namespace Shared.ImportExport;

public record ImportRowError(int RowNumber, string Message);

public record ImportResult(
    int Created,
    int Updated,
    int Skipped,
    IReadOnlyList<ImportRowError> Errors)
{
    public int TotalProcessed => Created + Updated + Skipped + Errors.Count;
    public bool HasErrors => Errors.Count > 0;

    public static ImportResult Empty => new(0, 0, 0, []);
}

public enum TabularFormat
{
    Csv,
    Xlsx,
}

public static class TabularFormatParser
{
    public static TabularFormat Parse(string? format, TabularFormat fallback = TabularFormat.Xlsx)
    {
        if (string.IsNullOrWhiteSpace(format)) return fallback;
        return format.Trim().ToLowerInvariant() switch
        {
            "csv" => TabularFormat.Csv,
            "xlsx" or "excel" => TabularFormat.Xlsx,
            _ => throw new ArgumentException("Định dạng không hợp lệ. Dùng csv hoặc xlsx."),
        };
    }

    public static string ContentType(TabularFormat format) => format switch
    {
        TabularFormat.Csv => "text/csv",
        TabularFormat.Xlsx => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => "application/octet-stream",
    };

    public static string FileExtension(TabularFormat format) => format switch
    {
        TabularFormat.Csv => "csv",
        TabularFormat.Xlsx => "xlsx",
        _ => "bin",
    };
}

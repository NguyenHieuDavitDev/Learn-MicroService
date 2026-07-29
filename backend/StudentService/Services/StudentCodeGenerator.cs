using System.Text.RegularExpressions;

namespace StudentService.Services;

public static partial class StudentCodeGenerator
{
    private const string Prefix = "HV";

    // Chấp nhận cả HV (mới) và SV (dữ liệu cũ) để không trùng số thứ tự.
    [GeneratedRegex(@"^(?:HV|SV)(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex StudentCodePattern();

    public static string Format(int sequence) => $"{Prefix}{sequence:D3}";

    public static int GetMaxSequence(IEnumerable<string> studentCodes)
    {
        var max = 0;
        foreach (var code in studentCodes)
        {
            var match = StudentCodePattern().Match(code.Trim());
            if (match.Success && int.TryParse(match.Groups[1].Value, out var n) && n > max)
                max = n;
        }
        return max;
    }
}

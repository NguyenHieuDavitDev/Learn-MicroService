using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;

namespace Shared.ImportExport;

public static class TabularIO
{
    private static readonly CsvConfiguration CsvConfig = new(CultureInfo.InvariantCulture)
    {
        HasHeaderRecord = true,
        MissingFieldFound = null,
        BadDataFound = null,
        TrimOptions = TrimOptions.Trim,
        HeaderValidated = null,
    };

    public static List<Dictionary<string, string?>> Read(Stream stream, TabularFormat format, string? sheetName = null)
    {
        stream.Position = 0;
        return format switch
        {
            TabularFormat.Csv => ReadCsv(stream),
            TabularFormat.Xlsx => ReadXlsx(stream, sheetName),
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };
    }

    public static byte[] Write(
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<string?>> rows,
        TabularFormat format,
        string sheetName = "Data")
    {
        return format switch
        {
            TabularFormat.Csv => WriteCsv(headers, rows),
            TabularFormat.Xlsx => WriteXlsx(headers, rows, sheetName),
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };
    }

    public static byte[] WriteTemplate(IReadOnlyList<string> headers, TabularFormat format, string sheetName = "Data") =>
        Write(headers, [], format, sheetName);

    public static string? Get(Dictionary<string, string?> row, params string[] keys)
    {
        foreach (var key in keys)
        {
            foreach (var (k, v) in row)
            {
                if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
                    return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
            }
        }
        return null;
    }

    public static bool TryGetRequired(Dictionary<string, string?> row, string key, out string value, out string? error)
    {
        var raw = Get(row, key);
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = "";
            error = $"Thiếu cột bắt buộc '{key}'";
            return false;
        }
        value = raw;
        error = null;
        return true;
    }

    private static List<Dictionary<string, string?>> ReadCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        using var csv = new CsvReader(reader, CsvConfig);
        var rows = new List<Dictionary<string, string?>>();
        if (!csv.Read() || !csv.ReadHeader() || csv.HeaderRecord is null)
            return rows;

        var headers = csv.HeaderRecord;
        while (csv.Read())
        {
            var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            var empty = true;
            for (var i = 0; i < headers.Length; i++)
            {
                var value = csv.GetField(i);
                if (!string.IsNullOrWhiteSpace(value)) empty = false;
                dict[headers[i]] = value;
            }
            if (!empty) rows.Add(dict);
        }
        return rows;
    }

    private static List<Dictionary<string, string?>> ReadXlsx(Stream stream, string? sheetName)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = string.IsNullOrWhiteSpace(sheetName)
            ? workbook.Worksheets.First()
            : workbook.Worksheets.FirstOrDefault(ws =>
                  string.Equals(ws.Name, sheetName, StringComparison.OrdinalIgnoreCase))
              ?? throw new ArgumentException($"Không tìm thấy sheet '{sheetName}'");

        var rows = new List<Dictionary<string, string?>>();
        var used = sheet.RangeUsed();
        if (used is null) return rows;

        var firstRow = used.FirstRow();
        var headers = new List<string>();
        foreach (var cell in firstRow.CellsUsed())
            headers.Add(cell.GetString().Trim());

        if (headers.Count == 0) return rows;

        foreach (var row in used.RowsUsed().Skip(1))
        {
            var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            var empty = true;
            for (var i = 0; i < headers.Count; i++)
            {
                var value = row.Cell(i + 1).GetFormattedString()?.Trim();
                if (!string.IsNullOrWhiteSpace(value)) empty = false;
                dict[headers[i]] = value;
            }
            if (!empty) rows.Add(dict);
        }
        return rows;
    }

    private static byte[] WriteCsv(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows)
    {
        using var ms = new MemoryStream();
        using (var writer = new StreamWriter(ms, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true))
        using (var csv = new CsvWriter(writer, CsvConfig))
        {
            foreach (var h in headers) csv.WriteField(h);
            csv.NextRecord();
            foreach (var row in rows)
            {
                for (var i = 0; i < headers.Count; i++)
                    csv.WriteField(i < row.Count ? row[i] : null);
                csv.NextRecord();
            }
        }
        return ms.ToArray();
    }

    private static byte[] WriteXlsx(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows, string sheetName)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(sheetName);
        for (var i = 0; i < headers.Count; i++)
            sheet.Cell(1, i + 1).Value = headers[i];
        sheet.Row(1).Style.Font.Bold = true;

        var r = 2;
        foreach (var row in rows)
        {
            for (var i = 0; i < headers.Count; i++)
                sheet.Cell(r, i + 1).Value = i < row.Count ? row[i] : null;
            r++;
        }
        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}

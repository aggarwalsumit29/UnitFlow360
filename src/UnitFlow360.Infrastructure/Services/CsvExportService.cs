namespace UnitFlow360.Infrastructure.Services;

public static class CsvExportService
{
    public static string ToCsv(IEnumerable<string> headers, IEnumerable<IEnumerable<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        var lines = new List<string> { string.Join(",", headers.Select(Escape)) };
        foreach (var row in rows)
            lines.Add(string.Join(",", row.Select(Escape)));
        return string.Join("\r\n", lines) + "\r\n";
    }

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        if (value.Contains('"') || value.Contains(',') || value.Contains('\r') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}

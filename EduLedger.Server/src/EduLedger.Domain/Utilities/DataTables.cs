using System.Text;

namespace EduLedger.Domain.Utilities;

public class DataTables
{
    public int Draw { get; set; }
    public int Start { get; set; }
    public int Length { get; set; }
    public SortColumn[]? Order { get; set; }
    public DataTablesSearch? Search { get; set; }

    public int PageIndex => Length > 0 ? (Start / Length) + 1 : 1;

    public int PageSize => Length == 0 ? 10 : Length;

    public static object EmptyResult => new { recordsTotal = 0, recordsFiltered = 0, data = Array.Empty<string[]>() };

    public object GetMeta(int total, int totalDisplay)
    {
        return new
        {
            totalPages = PageSize <= 0 ? 0 : (int)Math.Ceiling(totalDisplay / (double)PageSize),
            recordsTotal = total,
            recordsFiltered = totalDisplay
        };
    }

    public string? FormatSortExpression(params string?[] columns)
    {
        if (Order is null || Order.Length == 0)
            return null;

        StringBuilder columnBuilder = new StringBuilder();
        var hasSortColumn = false;

        for (int i = 0; i < Order.Length; i++)
        {
            var columnIndex = Order[i].Column;
            if (columnIndex < 0 || columnIndex >= columns.Length || string.IsNullOrWhiteSpace(columns[columnIndex]))
                continue;

            if (hasSortColumn)
                columnBuilder.Append(", ");

            columnBuilder.Append(columns[columnIndex])
                .Append(" ")
                .Append(string.Equals(Order[i].Dir, "desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC");
            hasSortColumn = true;
        }

        return hasSortColumn ? columnBuilder.ToString() : null;
    }
}

public struct SortColumn
{
    public int Column { get; set; }
    public string Dir { get; set; }
}

public struct DataTablesSearch
{
    public bool Regex { get; set; }
    public string Value { get; set; }
}
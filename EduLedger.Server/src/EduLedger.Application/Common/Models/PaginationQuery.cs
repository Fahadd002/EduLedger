namespace EduLedger.Application.Common.Models;

public class PaginationQuery
{
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SearchText { get; set; }
    public string? SortText { get; set; }
}
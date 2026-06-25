namespace SpringCo.Application.Common;

public class PageQuery
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;

    public int Page { get; set; } = 1;
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > MaxPageSize ? 20 : value;
    }
    public string? SortBy { get; set; }
    public bool Desc { get; set; }
}

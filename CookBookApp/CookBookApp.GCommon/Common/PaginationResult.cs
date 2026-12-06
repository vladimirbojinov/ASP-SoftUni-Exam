namespace CookBookApp.GCommon.Common;

public class PaginationResult<T>(
    T[] values,
    int totalItems,
    int pageNumber,
    int pageSize
)
{
    public T[] Values { get; } = values;

    public int TotalItems { get; } = totalItems;

    public int CurrentPage { get; } = pageNumber;

    public int PageSize { get; } = pageSize;

    public int TotalPages { get; } = (int)Math.Ceiling((double)totalItems / pageSize);
}

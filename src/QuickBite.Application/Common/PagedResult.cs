namespace QuickBite.Application.Common;

/// <summary>
/// One page of a list, plus what the caller needs to show paging controls.
/// Every list endpoint returns this shape (brief: "lists are returned one page at a time").
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

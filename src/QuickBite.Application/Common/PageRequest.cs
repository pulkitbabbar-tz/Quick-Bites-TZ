using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Common;

/// <summary>Paging query-string values shared by all list endpoints: ?page=1&amp;pageSize=20.</summary>
public record PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>1-based page number.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    /// <summary>How many items per page (1 to 100).</summary>
    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;
}

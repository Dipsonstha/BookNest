namespace Marketplace.Api.Dtos;

/// <summary>
/// One page of results, with everything a client needs to render paging controls without a
/// second request.
/// </summary>
/// <remarks>
/// The legacy application had no pagination at all: the home page fetched every listing and
/// filtered in the browser. Every collection endpoint here returns this shape.
/// </remarks>
public sealed record PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public required int TotalCount { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    public static PagedResult<T> Empty(int page, int pageSize) => new()
    {
        Items = [],
        Page = page,
        PageSize = pageSize,
        TotalCount = 0,
    };
}

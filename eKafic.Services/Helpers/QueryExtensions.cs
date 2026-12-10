using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Helpers;

public static class QueryExtensions
{
    /// <summary>Paginacija u bazi; veličina stranice je ograničena u BaseSearchObject (AppConstants.MaxPageSize).</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, BaseSearchObject search, CancellationToken ct = default)
    {
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .ToListAsync(ct);

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = search.Page,
            PageSize = search.PageSize
        };
    }
}

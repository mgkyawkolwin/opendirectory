using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace OpenDirectory.Presentation.Admin.Client.Components;

/// <summary>
/// Keeps a server-paged <see cref="MudTableBase"/> page and page size in the URL
/// (<c>?page=n</c> is 1-based, <c>?size=n</c> is the rows per page) so that the browser
/// Back and Forward buttons restore the table position. Filters are not stored here.
/// </summary>
public sealed class TablePagingUrl
{
    private readonly NavigationManager _navigation;
    private readonly int[] _pageSizes;
    private readonly int _defaultSize;

    public TablePagingUrl(NavigationManager navigation, int[] pageSizes, int defaultSize = 10)
    {
        _navigation = navigation;
        _pageSizes = pageSizes;
        _defaultSize = defaultSize;
        PageSize = defaultSize;
    }

    /// <summary>Zero-based page index, the same convention as <see cref="MudTableBase.CurrentPage"/>.</summary>
    public int Page { get; private set; }

    public int PageSize { get; private set; }

    /// <summary>
    /// Reads <c>page</c> and <c>size</c> from the URL. Returns <c>true</c> when the state changed,
    /// so the caller knows to push it into the table.
    /// </summary>
    public bool Apply(int? pageParam, int? sizeParam)
    {
        var page = Math.Max(0, (pageParam ?? 1) - 1);
        var size = sizeParam is int s && Array.IndexOf(_pageSizes, s) >= 0 ? s : _defaultSize;

        if (page == Page && size == PageSize)
            return false;

        Page = page;
        PageSize = size;
        return true;
    }

    /// <summary>
    /// Called from the table's <c>ServerData</c> handler with the table's own state.
    /// When the user changed the page, a history entry is added. When the size changed,
    /// the entry is replaced because the table resets to the first page.
    /// Because the state is stored before navigating, the resulting <c>Apply</c> call is a no-op.
    /// </summary>
    public void Track(int page, int size)
    {
        if (page == Page && size == PageSize)
            return;

        var sizeChanged = size != PageSize;
        Page = page;
        PageSize = size;

        var uri = _navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
        {
            ["page"] = page + 1,
            ["size"] = size,
        });
        _navigation.NavigateTo(uri, replace: sizeChanged);
    }

    /// <summary>
    /// Pushes the URL state into the table. Used after Back or Forward, when the URL changed
    /// but the table did not. Each change triggers one <c>ServerData</c> reload.
    /// </summary>
    public void ApplyToTable(MudTableBase table)
    {
        if (table.RowsPerPage != PageSize)
            table.SetRowsPerPage(PageSize);

        if (table.CurrentPage != Page)
            table.NavigateTo(Page);
    }
}

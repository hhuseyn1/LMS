using LMS.Admin.Models;
using LMS.Client.ApiClients;

namespace LMS.Admin.Services;

public class TeacherReviewTableDataSource(TeacherReviewApiClient reviewApiClient, string? search = null) : ITableDataSource<TeacherReviewTableItem>
{
    private readonly TeacherReviewApiClient _reviewApiClient = reviewApiClient;
    private readonly string? _search = search;

    public bool SupportsPagination => true;

    public async Task<TableContent<TeacherReviewTableItem>> GetItems(TableContentRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        var textFilter = request.Filter as TextColumnFilter;

        var filterBy = textFilter?.Key;
        var filterValue = textFilter?.Value;

        if (string.IsNullOrWhiteSpace(filterBy) && !string.IsNullOrWhiteSpace(_search))
        {
            filterBy = "TeacherName";
            filterValue = _search;
        }

        var page = await _reviewApiClient.GetAllAsync(
            request.Skip,
            request.Take,
            filterBy,
            filterValue,
            request.Sort?.Key,
            request.Sort?.IsDescending ?? false);

        return new TableContent<TeacherReviewTableItem>
        {
            Count = page.Count,
            Items = page.Items.Select(r => new TeacherReviewTableItem(r))
        };
    }
}

using LMS.Admin.Models;
using LMS.Infrastructure.ApiClients;

namespace LMS.Admin.Services;

public class TeacherTableDataSource(TeacherApiClient teacherApiClient, string? search = null) : ITableDataSource<TeacherTableItem>
{
    private readonly TeacherApiClient _teacherApiClient = teacherApiClient;
    private readonly string? _search = search;

    public bool SupportsPagination => true;

    public async Task<TableContent<TeacherTableItem>> GetItems(TableContentRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        var textFilter = request.Filter as TextColumnFilter;

        var filterBy = textFilter?.Key;
        var filterValue = textFilter?.Value;

        if (string.IsNullOrWhiteSpace(filterBy) && !string.IsNullOrWhiteSpace(_search))
        {
            filterBy = "Name";
            filterValue = _search;
        }

        var page = await _teacherApiClient.GetTeachersAsync(
            request.Skip,
            request.Take,
            filterBy,
            filterValue,
            request.Sort?.Key,
            request.Sort?.IsDescending ?? false);

        return new TableContent<TeacherTableItem>
        {
            Count = page.Count,
            Items = page.Items.Select(t => new TeacherTableItem(t))
        };
    }
}
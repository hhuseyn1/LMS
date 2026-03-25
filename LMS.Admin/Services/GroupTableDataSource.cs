using LMS.Admin.Models;
using LMS.Infrastructure.ApiClients;

namespace LMS.Admin.Services;

public class GroupTableDataSource(GroupApiClient groupApiClient, string? search = null, bool isTeacher = false) : ITableDataSource<GroupTableItem>
{
    private readonly GroupApiClient _groupApiClient = groupApiClient;
    private readonly string? _search = search;
    private readonly bool _isTeacher = isTeacher;

    public bool SupportsPagination => true;

    public async Task<TableContent<GroupTableItem>> GetItems(TableContentRequest request)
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

        var groupPage = _isTeacher
            ? await _groupApiClient.GetTeacherGroupsAsync(request.Skip, request.Take)
            : await _groupApiClient.GetGroupsAsync(request.Skip, request.Take, filterBy, filterValue, request.Sort?.Key, request.Sort?.IsDescending);

        return new TableContent<GroupTableItem>
        {
            Count = groupPage.Count,
            Items = groupPage.Items.Select(group => new GroupTableItem(group))
        };
    }
}
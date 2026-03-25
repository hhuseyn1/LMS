using LMS.Admin.Models;
using LMS.Infrastructure.ApiClients;

namespace LMS.Admin.Services;

public class ManagerTableDataSource(ManagerApiClient managerApiClient) : ITableDataSource<ManagerTableItem>
{
    private readonly ManagerApiClient _managerApiClient = managerApiClient;

    public bool SupportsPagination => true;

    public async Task<TableContent<ManagerTableItem>> GetItems(TableContentRequest request)
    {
        var textFilter = request.Filter as TextColumnFilter;

        var userPage = await _managerApiClient.GetManagersAsync(request.Skip, request.Take, textFilter?.Key, textFilter?.Value, request.Sort?.Key, request.Sort?.IsDescending);

        return new TableContent<ManagerTableItem>
        {
            Count = userPage.Count,
            Items = userPage.Items.Select(loan => new ManagerTableItem(loan))
        };
    }
}
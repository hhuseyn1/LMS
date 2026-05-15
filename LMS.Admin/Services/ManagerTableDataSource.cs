using LMS.Admin.Models;
using LMS.Domain.Models;
using LMS.Infrastructure.ApiClients;

namespace LMS.Admin.Services;

public class ManagerTableDataSource(ManagerApiClient managerApiClient, string? search = null) : ITableDataSource<ManagerTableItem>
{
    private readonly ManagerApiClient _managerApiClient = managerApiClient;
    private readonly string? _search = search;

    public bool SupportsPagination => true;

    public async Task<TableContent<ManagerTableItem>> GetItems(TableContentRequest request)
    {
        var textFilter = request.Filter as TextColumnFilter;

        var useLocalSearch = !string.IsNullOrWhiteSpace(_search);
        var backendSkip = useLocalSearch ? 0 : request.Skip;
        var backendTake = useLocalSearch ? 100 : request.Take;

        var userPage = await _managerApiClient.GetManagersAsync(backendSkip, backendTake, textFilter?.Key, textFilter?.Value, request.Sort?.Key, request.Sort?.IsDescending);

        IEnumerable<ManagerModel> managers = userPage.Items;

        if (useLocalSearch)
        {
            var term = _search!.Trim();
            managers = managers.Where(m =>
                (!string.IsNullOrEmpty(m.Name) && m.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(m.Surname) && m.Surname.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        var totalCount = useLocalSearch ? managers.Count() : userPage.Count;

        if (useLocalSearch)
            managers = managers.Skip(request.Skip).Take(request.Take);

        return new TableContent<ManagerTableItem>
        {
            Count = totalCount,
            Items = managers.Select(m => new ManagerTableItem(m))
        };
    }
}
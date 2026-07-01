using LMS.Admin.Models;
using LMS.Client.ApiClients;

namespace LMS.Admin.Services;

public class OverdueStudentTableDataSource(PaymentApiClient paymentApiClient) : ITableDataSource<OverdueStudentTableItem>
{
    private readonly PaymentApiClient _paymentApiClient = paymentApiClient;

    public bool SupportsPagination => true;

    public async Task<TableContent<OverdueStudentTableItem>> GetItems(TableContentRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        // The only sortable column is "days overdue"; default to most-overdue-first.
        var page = await _paymentApiClient.GetOverdueStudentsAsync(
            request.Skip,
            request.Take,
            request.Sort?.Key ?? "DaysOverdue",
            request.Sort?.IsDescending ?? true);

        return new TableContent<OverdueStudentTableItem>
        {
            Count = page.Count,
            Items = page.Items.Select(s => new OverdueStudentTableItem(s))
        };
    }
}

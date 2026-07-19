using LMS.Admin.Models;
using LMS.Admin.ApiClients;

namespace LMS.Admin.Services;

public class OverdueStudentTableDataSource(PaymentApiClient paymentApiClient) : ITableDataSource<OverdueStudentTableItem>
{
    private readonly PaymentApiClient _paymentApiClient = paymentApiClient;

    public bool SupportsPagination => true;

    public async Task<TableContent<OverdueStudentTableItem>> GetItems(TableContentRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        var textFilter = request.Filter as TextColumnFilter;

        // Default sort is "days overdue", most-overdue-first. Search supports student name and group.
        var page = await _paymentApiClient.GetOverdueStudentsAsync(
            request.Skip,
            request.Take,
            request.Sort?.Key ?? "DaysOverdue",
            request.Sort?.IsDescending ?? true,
            textFilter?.Key,
            textFilter?.Value);

        return new TableContent<OverdueStudentTableItem>
        {
            Count = page.Count,
            Items = page.Items.Select(s => new OverdueStudentTableItem(s))
        };
    }
}

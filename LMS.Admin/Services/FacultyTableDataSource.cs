using LMS.Admin.Models;
using LMS.Admin.ApiClients;

namespace LMS.Admin.Services;

public class FacultyTableDataSource(FacultyApiClient facultyApiClient) : ITableDataSource<FacultyTableItem>
{
    private readonly FacultyApiClient _facultyApiClient = facultyApiClient;

    public bool SupportsPagination => true;

    public async Task<TableContent<FacultyTableItem>> GetItems(TableContentRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        var textFilter = request.Filter as TextColumnFilter;

        var page = await _facultyApiClient.GetFacultiesPageAsync(
            request.Skip,
            request.Take,
            textFilter?.Key,
            textFilter?.Value,
            request.Sort?.Key,
            request.Sort?.IsDescending);

        return new TableContent<FacultyTableItem>
        {
            Count = page.Count,
            Items = page.Items.Select(f => new FacultyTableItem(f))
        };
    }
}

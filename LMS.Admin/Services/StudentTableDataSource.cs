using LMS.Admin.Models;
using LMS.Domain.Models;
using LMS.Admin.ApiClients;

namespace LMS.Admin.Services;

public class StudentTableDataSource : ITableDataSource<StudentTableItem>
{
    private readonly StudentApiClient? _studentApiClient;
    private readonly GroupApiClient? _groupApiClient;
    private readonly Guid? _groupId;
    private readonly string? _search;
    private readonly bool _useGroupApi;
    private readonly Guid? _facultyId;

    public StudentTableDataSource(StudentApiClient studentApiClient, string? search = null, Guid? facultyId = null)
    {
        _studentApiClient = studentApiClient;
        _groupId = null;
        _search = search;
        _useGroupApi = false;
        _facultyId = facultyId;
    }

    public StudentTableDataSource(StudentApiClient studentApiClient, Guid groupId)
    {
        _studentApiClient = studentApiClient;
        _groupId = groupId;
        _search = null;
        _useGroupApi = false;
        _facultyId = null;
    }

    public StudentTableDataSource(GroupApiClient groupApiClient, Guid groupId, string? search = null)
    {
        _groupApiClient = groupApiClient;
        _groupId = groupId;
        _search = search;
        _useGroupApi = true;
        _facultyId = null;
    }

    public bool SupportsPagination => true;

    public async Task<TableContent<StudentTableItem>> GetItems(TableContentRequest request)
    {
        if (_useGroupApi && _groupApiClient is not null && _groupId.HasValue)
        {
            return await GetStudentsFromGroupApiAsync(request);
        }

        return await GetStudentsFromStudentApiAsync(request);
    }

    private async Task<TableContent<StudentTableItem>> GetStudentsFromGroupApiAsync(TableContentRequest request)
    {
        var studentPage = await _groupApiClient!.GetTeacherGroupStudentsAsync(
            _groupId!.Value,
            request.Skip,
            request.Take,
            _search,
            request.Sort?.Key,
            request.Sort?.IsDescending);

        return new TableContent<StudentTableItem>
        {
            Count = studentPage.Count,
            Items = studentPage.Items.Select(student => new StudentTableItem(student))
        };
    }

    private async Task<TableContent<StudentTableItem>> GetStudentsFromStudentApiAsync(TableContentRequest request)
    {
        var textFilter = request.Filter as TextColumnFilter;

        var filterBy = textFilter?.Key;
        var filterValue = textFilter?.Value;

        var useLocalPaging = _groupId.HasValue || !string.IsNullOrWhiteSpace(_search);

        var backendSkip = useLocalPaging ? 0 : request.Skip;
        var backendTake = useLocalPaging ? 100 : request.Take;

        var studentPage = await _studentApiClient!.GetStudentsAsync(backendSkip,
          backendTake,
            filterBy,
            filterValue,
            request.Sort?.Key,
            request.Sort?.IsDescending,
            _facultyId);

        IEnumerable<StudentModel> students = studentPage.Items;

        if (_groupId.HasValue)
        {
            students = students.Where(student => student.GroupId == _groupId.Value);
        }

        if (!string.IsNullOrWhiteSpace(_search))
        {
            var term = _search.Trim();

            students = students.Where(student =>
                (!string.IsNullOrEmpty(student.Name) &&
                 student.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                ||
                (!string.IsNullOrEmpty(student.Surname) &&
                 student.Surname.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        // When the backend pages the data (no local group/search filter), the true total is the
        // API's page count — not students.Count(), which here is only the current page's items.
        var totalCount = useLocalPaging ? students.Count() : studentPage.Count;

        if (useLocalPaging)
        {
            students = students
                .Skip(request.Skip)
                .Take(request.Take);
        }

        return new TableContent<StudentTableItem>
        {
            Count = totalCount,
            Items = students.Select(student => new StudentTableItem(student))
        };
    }
}
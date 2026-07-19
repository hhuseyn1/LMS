using LMS.Admin.Models;
using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Admin.ApiClients;

namespace LMS.Admin.Services;

public class NewsTableDataSource : ITableDataSource<NewsTableItem>
{
    private readonly NewsApiClient _newsApiClient;
    private readonly bool _isTeacher;
    private readonly bool _isStudent;
    private readonly NewsTypes? _typeFilter;

    public NewsTableDataSource(NewsApiClient newsApiClient)
    {
        _newsApiClient = newsApiClient;
        _isTeacher = false;
        _isStudent = false;
    }

    public NewsTableDataSource(NewsApiClient newsApiClient, bool isTeacher)
    {
        _newsApiClient = newsApiClient;
        _isTeacher = isTeacher;
        _isStudent = false;
    }

    public NewsTableDataSource(NewsApiClient newsApiClient, bool isTeacher, bool isStudent)
    {
        _newsApiClient = newsApiClient;
        _isTeacher = isTeacher;
        _isStudent = isStudent;
    }

    // Admin/manager view: optionally restrict the list to a single news type.
    public NewsTableDataSource(NewsApiClient newsApiClient, NewsTypes? typeFilter)
    {
        _newsApiClient = newsApiClient;
        _isTeacher = false;
        _isStudent = false;
        _typeFilter = typeFilter;
    }

    public bool SupportsPagination => true;

    public async Task<TableContent<NewsTableItem>> GetItems(TableContentRequest request)
    {
        var textFilter = request.Filter as TextColumnFilter;

        Page<NewsModel> newsPage;

        if (_isStudent)
            newsPage = await _newsApiClient.GetPublicNewsAsync(request.Skip, request.Take, request.Sort?.Key,request.Sort?.IsDescending);
        else if (_isTeacher)
            newsPage = await _newsApiClient.GetTeacherNewsAsync(request.Skip, request.Take, request.Sort?.Key, request.Sort?.IsDescending);
        else
            newsPage = await _newsApiClient.GetNewsAsync(request.Skip, request.Take, textFilter?.Key, textFilter?.Value, request.Sort?.Key, request.Sort?.IsDescending, _typeFilter);

        return new TableContent<NewsTableItem>
        {
            Count = newsPage.Count,
            Items = newsPage.Items.Select(news => new NewsTableItem(news))
        };
    }
}
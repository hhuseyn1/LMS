namespace LMS.Admin.Models;

public interface ITableDataSource<T>
{
    bool SupportsPagination { get; }

    Task<TableContent<T>> GetItems(TableContentRequest request);
}
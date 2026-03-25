namespace LMS.Admin.Models;

public class ColumnSort(string key, bool isDescending) : ColumnFilter(key)
{
    public bool IsDescending { get; set; } = isDescending;
}
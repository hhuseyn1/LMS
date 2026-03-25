namespace LMS.Admin.Models;

public class TextColumnFilter(string key, string text) : ColumnFilter(key)
{
    public string Value { get; set; } = text;
}
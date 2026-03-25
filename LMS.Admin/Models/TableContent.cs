namespace LMS.Admin.Models;

public class TableContent<TItem>
{
    public IEnumerable<TItem> Items { get; set; } = [];

    public int Count { get; set; }
}
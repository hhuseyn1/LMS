namespace LMS.Admin.Models;

public class TableContentRequest
{
    public ColumnFilter? Filter { get; set; }

    public ColumnSort? Sort { get; set; }

    public int Skip { get; set; }

    public int Take { get; set; }
}
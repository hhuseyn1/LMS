namespace LMS.Domain.Models;

public class SessionModel
{
    public Guid Id { get; set; }
    public DateTime Created { get; set; }
    public DateTime Expires { get; set; }
    public DateTime? Refreshed { get; set; }
}
namespace LMS.Domain.Entities;

public class Session : BaseEntity
{
    public Session()
    {
        User = null!;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; }

    public Guid AccessTokenId { get; set; }
    public Guid RefreshTokenId { get; set; }
    public DateTime? Refreshed { get; set; }
    public DateTime Expires { get; set; }
}
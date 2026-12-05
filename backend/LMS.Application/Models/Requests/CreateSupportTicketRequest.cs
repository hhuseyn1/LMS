namespace LMS.Application.Models.Requests;

public class CreateSupportTicketRequest
{
    public string Title { get; set; } = null!;
    public string InitialMessage { get; set; } = null!;
}

namespace LMS.Domain.Exceptions;

public class SupportTicketNotFoundException(Guid ticketId)
    : NotFoundException($"Support ticket '{ticketId}' tapılmadı.");

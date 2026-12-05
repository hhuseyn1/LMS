namespace LMS.Domain.Exceptions;

public class MarketOrderNotFoundException : NotFoundException
{
    public MarketOrderNotFoundException(Guid orderId)
        : base($"Marketplace order with id '{orderId}' not found.") { }
}

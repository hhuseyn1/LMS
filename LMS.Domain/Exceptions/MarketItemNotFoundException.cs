namespace LMS.Domain.Exceptions;

public class MarketItemNotFoundException : NotFoundException
{
    public MarketItemNotFoundException(Guid itemId)
        : base($"Marketplace item with id '{itemId}' not found.") { }
}

namespace LMS.Domain.Exceptions;

public class CouponNotFoundException : NotFoundException
{
    public CouponNotFoundException(Guid id)
        : base($"Coupon '{id}' not found.")
    {
    }

    public CouponNotFoundException(string code)
        : base($"Coupon with code '{code}' not found or is not valid.")
    {
    }
}

namespace LMS.Domain.Models.Requests;

public class CreatePaymentScheduleRequest
{
    public string? Description { get; set; }
    public CreateInstallmentRequest[] Installments { get; set; } = [];
}

public class CreateInstallmentRequest
{
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public string? Label { get; set; }
}

using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators.Support;

public class UpdateSupportTicketStatusRequestValidator : AbstractValidator<UpdateSupportTicketStatusRequest>
{
    public UpdateSupportTicketStatusRequestValidator()
    {
        RuleFor(request => request.Status).IsInEnum();
    }
}

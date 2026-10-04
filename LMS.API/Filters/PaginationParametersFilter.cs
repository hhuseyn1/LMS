using LMS.Domain.Models.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LMS.API.Filters;

public class PaginationParametersFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        foreach (var name in new[] { "skip", "take" })
        {
            if (context.ActionArguments.TryGetValue(name, out var value) && value is int number && number < 0)
            {
                context.Result = new BadRequestObjectResult(new ErrorResponse($"'{name}' cannot be negative."));
                return;
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}

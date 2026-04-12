using LMS.Domain.Exceptions;
using LMS.Domain.Models.Responses;
using System.Net.Mime;

namespace LMS.API.Middlewares;

public class GlobalExceptionHandlingMiddleware(
    ILogger<GlobalExceptionHandlingMiddleware> logger,
    IWebHostEnvironment env) : IMiddleware
{
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger = logger;
    private readonly IWebHostEnvironment _env = env;

    private static readonly Action<ILogger, Exception> LogError = LoggerMessage.Define(LogLevel.Error, new EventId(0, nameof(GlobalExceptionHandlingMiddleware)), "Error");
    private static readonly Action<ILogger, Exception> LogWarning = LoggerMessage.Define(LogLevel.Warning, new EventId(1, nameof(GlobalExceptionHandlingMiddleware)), "Warning");

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (ParameterValidationException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, ex.Message);
        }
        catch (AccessDeniedException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (ForbiddenException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (UserNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (StudentNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (GroupNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (SessionNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (UserAlreadyExistsException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (GraduationAlreadyRecordedException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (ExamNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (ExamSubmissionNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (TranscriptNotAvailableException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            LogError(_logger, ex);
            var message = _env.IsDevelopment() ? ex.Message : "Internal Server Error";
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, message);
        }
    }

    private static Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = MediaTypeNames.Application.Json;
        return context.Response.WriteAsJsonAsync(new ErrorResponse(message));
    }
}
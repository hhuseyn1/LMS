using LMS.Domain.Exceptions;
using LMS.Domain.Models.Responses;
using Microsoft.EntityFrameworkCore;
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
        catch (ForbiddenException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (AccountFrozenException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (NotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (FileNotFoundException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, "File not found");
        }
        catch (AlreadyExistsException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (StudentDeletedException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status410Gone, ex.Message);
        }
        catch (PendingPaymentsException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (GroupCapacityExceededException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (StudentAlreadyHasActiveScheduleException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (ScheduleConflictException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (GraduationAlreadyRecordedException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (TooManyRequestsException ex)
        {
            LogWarning(_logger, ex);
            context.Response.Headers.RetryAfter = "900";
            await WriteErrorAsync(context, StatusCodes.Status429TooManyRequests, ex.Message);
        }
        catch (TranscriptNotAvailableException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (TeacherHasActiveLessonsException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                "This record was changed by someone else. Reload and try again.");
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {

            LogWarning(_logger, ex);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                "A record with the same unique value already exists.");
        }
        catch (Exception ex)
        {
            LogError(_logger, ex);
            var message = _env.IsDevelopment() ? ex.Message : "Internal Server Error";
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, message);
        }
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is Npgsql.PostgresException { SqlState: "23505" };

    private static Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = MediaTypeNames.Application.Json;
        return context.Response.WriteAsJsonAsync(new ErrorResponse(message));
    }
}

using LMS.Domain.Models.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LMS.API.Configs;

public static class ApiConfig
{
    public static IMvcBuilder SetupCustomModelValidationResponse(this IMvcBuilder builder)
    {
        builder.ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ErrorResponse(BuildMessage(context.ModelState))));

        return builder;
    }

    /// <summary>
    /// Picks the most useful model-state error. A body that fails to deserialize (for
    /// example text sent for a number) also leaves a generic "The request field is
    /// required." error on the action parameter, so errors on a specific field win, and
    /// JSON conversion errors are reworded so the client sees which field is wrong.
    /// </summary>
    private static string BuildMessage(ModelStateDictionary modelState)
    {
        var withErrors = modelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToList();

        if (withErrors.Count == 0)
            return "Unknown model validation error.";

        var fieldEntry = withErrors.LastOrDefault(entry => entry.Value!.Errors.Any(IsConversionError));
        var (key, state) = fieldEntry.Value is not null ? fieldEntry : withErrors.Last();
        var error = state!.Errors.Last();

        if (IsConversionError(error))
            return $"'{FieldName(key)}' has an invalid value.";

        return string.IsNullOrWhiteSpace(error.ErrorMessage) ? "The request is invalid." : error.ErrorMessage;
    }

    private static bool IsConversionError(ModelError error) =>
        error.Exception is not null
        || error.ErrorMessage.StartsWith("Input string", StringComparison.Ordinal)
        || error.ErrorMessage.StartsWith("Could not convert", StringComparison.Ordinal)
        || error.ErrorMessage.StartsWith("Error converting value", StringComparison.Ordinal)
        || error.ErrorMessage.StartsWith("Unexpected character", StringComparison.Ordinal);

    private static string FieldName(string key)
    {
        var name = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
        var dot = name.IndexOf('.');
        // "request.Stock" → "Stock"; keep nested paths like "Installments[0].Amount".
        return dot > 0 && !name[..dot].Contains('[') && char.IsLower(name[0]) ? name[(dot + 1)..] : name;
    }
}

using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Responses;

namespace LMS.Admin.Services;

public class ApiErrorHandlingHandler : DelegatingHandler
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (response.IsSuccessStatusCode)
            return response;

        string message;
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(
                _jsonOptions, cancellationToken);
            message = !string.IsNullOrWhiteSpace(error?.Message)
                ? error.Message
                : $"Request failed ({(int)response.StatusCode}).";
        }
        catch
        {
            message = $"Request failed ({(int)response.StatusCode}).";
        }

        throw new ApiRequestException(message);
    }
}

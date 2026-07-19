using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Web;
using LMS.Admin.Services;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Admin.ApiClients;

public class NewsApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public NewsApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
    }

    public async Task<Page<NewsModel>> GetNewsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool? isDescending = null, NewsTypes? type = null)
    {
        var sb = new StringBuilder("/Api/V1.0/News");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(filterBy))
            sb.Append($"&filterBy={HttpUtility.UrlEncode(filterBy)}");

        if (!string.IsNullOrWhiteSpace(filterValue))
            sb.Append($"&filterValue={HttpUtility.UrlEncode(filterValue)}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={HttpUtility.UrlEncode(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending}");

        if (type.HasValue)
            sb.Append($"&type={(int)type.Value}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<NewsModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<NewsModel>> GetPublicNewsAsync(int skip = 0, int take = 15, string? orderBy = null, bool? isDescending = null)
    {
        var sb = new StringBuilder("/Api/V1.0/News/Public");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={HttpUtility.UrlEncode(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<NewsModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<Page<NewsModel>> GetTeacherNewsAsync(int skip = 0, int take = 15, string? orderBy = null, bool? isDescending = null)
    {
        var sb = new StringBuilder("/Api/V1.0/News/Teacher");
        sb.Append($"?skip={skip}&take={take}");

        if (!string.IsNullOrWhiteSpace(orderBy))
            sb.Append($"&orderBy={HttpUtility.UrlEncode(orderBy)}");

        if (isDescending.HasValue)
            sb.Append($"&isDescending={isDescending}");

        var uri = sb.ToString();

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<Page<NewsModel>>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<NewsModel> GetNewsByIdAsync(Guid newsId)
    {
        var uri = $"/Api/V1.0/News/{newsId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<NewsModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<string> UploadNewsBannerAsync(Stream fileStream, string fileName)
    {
        var uri = "/Api/V1.0/News/Banner:Upload";

        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

        content.Add(streamContent, "file", fileName);

        var response = await _http.PostAsync(uri, content);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadAsStringAsync();
    }

    public async Task CreateNewsAsync(CreateNewsRequest request)
    {
        var uri = "/Api/V1.0/News";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateNewsAsync(Guid newsId, UpdateNewsRequest request)
    {
        var uri = $"/Api/V1.0/News/{newsId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteNewsAsync(Guid newsId)
    {
        var uri = $"/Api/V1.0/News/{newsId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }
}

using System.Net.Http.Json;
using System.Text.Json;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Services;

namespace LMS.Infrastructure.ApiClients;

public class RoomApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _serializerOptions;

    public RoomApiClient(HttpClient http)
    {
        _http = http;
        _serializerOptions = new JsonSerializerOptions();
        _serializerOptions.Converters.Add(new LocalDateTimeConverter());
    }

    public async Task<RoomModel[]> GetRoomsAsync()
    {
        var uri = "/Api/V1.0/Rooms";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<RoomModel[]>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task<RoomModel> GetRoomByIdAsync(int roomId)
    {
        var uri = $"/Api/V1.0/Rooms/{roomId}";

        var response = await _http.GetAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<RoomModel>(_serializerOptions)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }

    public async Task CreateRoomAsync(CreateRoomRequest request)
    {
        var uri = "/Api/V1.0/Rooms";

        var response = await _http.PostAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task UpdateRoomAsync(int roomId, UpdateRoomRequest request)
    {
        var uri = $"/Api/V1.0/Rooms/{roomId}";

        var response = await _http.PutAsJsonAsync(uri, request, _serializerOptions);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task DeleteRoomAsync(int roomId)
    {
        var uri = $"/Api/V1.0/Rooms/{roomId}";

        var response = await _http.DeleteAsync(uri);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions);
            throw new ApiRequestException(error?.Message);
        }
    }

    public async Task<RoomAvailabilityModel[]> GetRoomsAvailabilityAsync(
        DateOnly date,
        TimeSpan startTime,
        int durationMinutes,
        CancellationToken cancellationToken = default)
    {
        var uri = $"/Api/V1.0/Rooms/availability"
                + $"?date={date:yyyy-MM-dd}"
                + $"&startTime={startTime:hh\\:mm}"
                + $"&durationMinutes={durationMinutes}";

        var response = await _http.GetAsync(uri, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(_serializerOptions, cancellationToken);
            throw new ApiRequestException(error?.Message);
        }

        return await response.Content.ReadFromJsonAsync<RoomAvailabilityModel[]>(_serializerOptions, cancellationToken)
            ?? throw new ApiRequestException("Failed to parse response data.");
    }
}
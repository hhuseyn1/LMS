using System.Net.Http.Json;
using LMS.Application.Models.Requests;
using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Infrastructure.ApiClients;

public class SupportApiClient(HttpClient http)
{
    private const string Base = "/Api/V1.0/Support";

    public async Task<Page<SupportTicketModel>> GetTicketsAsync(int skip = 0, int take = 20, SupportTicketStatus? status = null)
    {
        var url = $"{Base}/Tickets?skip={skip}&take={take}";
        if (status.HasValue)
            url += $"&status={status.Value}";
        return await http.GetFromJsonAsync<Page<SupportTicketModel>>(url) ?? new();
    }

    public async Task<SupportTicketDetailModel> GetTicketDetailAsync(Guid ticketId)
        => await http.GetFromJsonAsync<SupportTicketDetailModel>($"{Base}/Tickets/{ticketId}")
           ?? throw new InvalidOperationException("Ticket məlumatı alınmadı.");

    public async Task<Guid> CreateTicketAsync(CreateSupportTicketRequest request)
    {
        var response = await http.PostAsJsonAsync($"{Base}/Tickets", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    public async Task UpdateStatusAsync(Guid ticketId, SupportTicketStatus status)
    {
        var response = await http.PatchAsJsonAsync($"{Base}/Tickets/{ticketId}/Status", new UpdateSupportTicketStatusRequest { Status = status });
        response.EnsureSuccessStatusCode();
    }

    public async Task CloseOwnTicketAsync(Guid ticketId)
    {
        var response = await http.PostAsync($"{Base}/Tickets/{ticketId}/Close", null);
        response.EnsureSuccessStatusCode();
    }

    public async Task<SupportAnalyticsModel> GetAnalyticsAsync()
        => await http.GetFromJsonAsync<SupportAnalyticsModel>($"{Base}/Analytics") ?? new();
}

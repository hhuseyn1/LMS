using System.Net;
using System.Net.Http.Headers;

namespace LMS.Admin.Services;

public class CustomAuthorizationMessageHandler(TokenProvider tokenProvider) : DelegatingHandler
{
    private readonly TokenProvider _tokenProvider = tokenProvider;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await _tokenProvider.SyncTokensWithStorageAsync();

        var token = await _tokenProvider.GetAccessTokenAsync();

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && _tokenProvider.IsAuthenticated)
        {
            var refreshed = await _tokenProvider.RefreshTokensAsync();

            if (refreshed)
            {
                var newToken = await _tokenProvider.GetAccessTokenAsync();

                var newRequest = await CloneRequestAsync(request);
                newRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newToken);

                response.Dispose();
                response = await base.SendAsync(newRequest, cancellationToken);
            }
        }

        return response;
    }

    private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (request.Content != null)
        {
            var content = await request.Content.ReadAsByteArrayAsync();
            clone.Content = new ByteArrayContent(content);

            foreach (var header in request.Content.Headers)
            {
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        return clone;
    }
}
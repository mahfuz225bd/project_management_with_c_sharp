using System.Net.Http.Json;

namespace ProjectManagement.Infrastructure.Http;

/// <summary>Small API health client used by the desktop connection indicator.</summary>
public sealed class ApiHealthClient(HttpClient httpClient)
{
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync("health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}

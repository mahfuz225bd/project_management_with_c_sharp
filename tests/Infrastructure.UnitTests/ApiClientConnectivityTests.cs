using System.Net;
using System.Net.Sockets;
using ProjectManagement.Infrastructure.Http;

namespace Infrastructure.UnitTests;

public sealed class ApiClientConnectivityTests
{
    [Fact]
    public async Task HealthCheckDistinguishesConnectionRefusedFromHttpResponse()
    {
        var refusal = new HttpRequestException("Connection refused.", new SocketException((int)SocketError.ConnectionRefused));
        using var httpClient = new HttpClient(new StubHandler((_, _) => Task.FromException<HttpResponseMessage>(refusal)))
        {
            BaseAddress = new Uri("https://localhost:7051/")
        };
        var apiClient = new ProjectManagementApiClient(httpClient);

        var result = await apiClient.CheckConnectionAsync(CancellationToken.None);

        Assert.False(result.IsReachable);
        Assert.Contains("connection was refused", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Same(refusal, result.Error);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            sendAsync(request, cancellationToken);
    }
}

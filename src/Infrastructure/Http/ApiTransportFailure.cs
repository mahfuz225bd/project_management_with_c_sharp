using System.Net.Sockets;
using System.Security.Authentication;

namespace ProjectManagement.Infrastructure.Http;

/// <summary>Maps HTTP transport failures to concise, non-secret desktop diagnostics.</summary>
public static class ApiTransportFailure
{
    public static string Describe(Exception exception)
    {
        if (exception is OperationCanceledException)
            return "The API request timed out.";

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is AuthenticationException)
                return "HTTPS certificate validation failed. Verify the localhost development certificate.";

            if (current is SocketException socketException)
            {
                return socketException.SocketErrorCode switch
                {
                    SocketError.ConnectionRefused => "The connection was refused. Start the API and confirm its listening port.",
                    SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain => "The API host name could not be resolved.",
                    SocketError.TimedOut => "The connection to the API timed out.",
                    _ => $"The network connection failed ({socketException.SocketErrorCode})."
                };
            }
        }

        if (exception is HttpRequestException requestException)
        {
            return requestException.HttpRequestError switch
            {
                HttpRequestError.NameResolutionError => "The API host name could not be resolved.",
                HttpRequestError.SecureConnectionError => "HTTPS negotiation or certificate validation failed.",
                HttpRequestError.ConnectionError => "The connection failed. Confirm the API is running at the configured address.",
                _ => $"The HTTP transport failed ({requestException.HttpRequestError})."
            };
        }

        return $"The HTTP transport failed ({exception.GetType().Name}).";
    }
}

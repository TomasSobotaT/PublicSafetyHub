using System.Net;

namespace PublicSafetyHub.Blazor.Errors;

public sealed class ApiResponseException(HttpStatusCode statusCode, string message, string code = null, int? retryAfterSeconds = null) : HttpRequestException(message, null, statusCode)
{
    public string Code { get; } = code;

    public int? RetryAfterSeconds { get; } = retryAfterSeconds;
}

using System.Net;

namespace PublicSafetyHub.Blazor.Errors;

public sealed class ApiResponseException(HttpStatusCode statusCode, string message, string code = null) : HttpRequestException(message, null, statusCode)
{
    public string Code { get; } = code;
}

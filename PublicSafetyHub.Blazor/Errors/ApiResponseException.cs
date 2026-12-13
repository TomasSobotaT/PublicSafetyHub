using System.Net;

namespace PublicSafetyHub.Blazor.Errors;

public sealed class ApiResponseException(HttpStatusCode statusCode, string message) : HttpRequestException(message, null, statusCode);

using PublicSafetyHub.Blazor.Errors;

namespace PublicSafetyHub.Blazor.Helpers;

public static class ApiResponseExtensions
{
    extension(HttpResponseMessage response)
    {
        public async Task EnsureApiSuccessAsync(string fallbackMessage)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var message = ApiErrorHelper.GetMessage(responseBody, fallbackMessage);
            var code = ApiErrorHelper.GetCode(responseBody);
            throw new ApiResponseException(response.StatusCode, message, code);
        }
    }
}

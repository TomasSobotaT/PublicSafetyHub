using PublicSafetyHub.Blazor.Errors;

namespace PublicSafetyHub.Blazor.Helpers;

public static class ApiResponseExtensions
{
    extension(HttpResponseMessage response)
    {
        public async Task EnsureApiSuccessAsync()
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var message = ApiErrorHelper.GetMessage(responseBody);
            var code = ApiErrorHelper.GetCode(responseBody);
            throw new ApiResponseException(response.StatusCode, message, code);
        }
    }
}

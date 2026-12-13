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
            throw ApiResponseException.FromBody(response.StatusCode, responseBody);
        }
    }
}

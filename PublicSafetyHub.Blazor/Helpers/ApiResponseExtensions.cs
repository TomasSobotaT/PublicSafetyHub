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
            var retryAfterSeconds = response.GetRetryAfterSeconds();

            throw new ApiResponseException(response.StatusCode, message, code, retryAfterSeconds);
        }

        public int? GetRetryAfterSeconds()
        {
            var retryAfter = response.Headers.RetryAfter;

            if (retryAfter is null)
            {
                return null;
            }

            var delta = retryAfter.Delta;

            if (delta.HasValue)
            {
                return Math.Max(1, (int)Math.Ceiling(delta.Value.TotalSeconds));
            }

            var retryDate = retryAfter.Date;

            if (retryDate.HasValue)
            {
                var remainingSeconds = (retryDate.Value - DateTimeOffset.UtcNow).TotalSeconds;
                return remainingSeconds > 0 ? (int)Math.Ceiling(remainingSeconds) : 1;
            }

            return null;
        }
    }
}

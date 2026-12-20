using System.Net.Http.Headers;
using PublicSafetyHub.Blazor.Helpers;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Handlers;

internal sealed class BearerTokenHandler(IAuthService authService, Uri apiBaseAddress) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (UrlHelper.IsSameOriginApiUri(request.RequestUri, apiBaseAddress))
        {
            var accessToken = await authService.GetAccessTokenAsync();

            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}

using System.Net.Http.Headers;
using PublicSafetyHub.Blazor.Services.Interfaces;

namespace PublicSafetyHub.Blazor.Handlers;

public sealed class LanguageHandler(ILanguageService languageService) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(languageService.Language));

        return base.SendAsync(request, cancellationToken);
    }
}

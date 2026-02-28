using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace FrontendTFG.Providers
{
    public sealed class CookieDelegatingHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            // Equivale a fetch(..., { credentials: 'include' })
            request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
            return base.SendAsync(request, ct);
        }
    }
}
// Jeton d'accès ajouté à chaque requête (scope : ressource/.default), gardé jusqu'à cinq minutes de son expiration
using System.Net.Http.Headers;
using Azure.Core;

namespace PpCanvas.Data;

sealed class TokenHandler(TokenCredential credential, string scope) : DelegatingHandler(new HttpClientHandler())
{
    AccessToken _token;
    // Le handler est partagé entre fils (HttpClient) et AccessToken est une struct : lecture et renouvellement sous verrou
    readonly Lock _lock = new();

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancel)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(cancel));
        return base.Send(request, cancel);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(cancel));
        return base.SendAsync(request, cancel);
    }

    string Token(CancellationToken cancel)
    {
        lock (_lock)
        {
            if (_token.ExpiresOn < DateTimeOffset.UtcNow.AddMinutes(5)) _token = credential.GetToken(new TokenRequestContext([scope]), cancel);
            return _token.Token;
        }
    }
}

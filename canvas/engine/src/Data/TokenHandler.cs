// Jeton d'accès ajouté à chaque requête (scope : ressource/.default), gardé jusqu'à cinq minutes de son expiration
using System.Net.Http.Headers;
using Azure.Core;

namespace PpCanvas.Data;

sealed class TokenHandler(TokenCredential credential, string scope) : DelegatingHandler(new HttpClientHandler())
{
    AccessToken _token;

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
        if (_token.ExpiresOn < DateTimeOffset.UtcNow.AddMinutes(5)) _token = credential.GetToken(new TokenRequestContext([scope]), cancel);
        return _token.Token;
    }
}

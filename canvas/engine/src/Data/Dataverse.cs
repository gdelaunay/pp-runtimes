// Connexion à un environnement Dataverse (Web API v9.2). Jeton : DefaultAzureCredential (variables AZURE_TENANT_ID,
// AZURE_CLIENT_ID et AZURE_CLIENT_SECRET d'un utilisateur d'application en CI, session az en dev), gardé jusqu'à son expiration.
using System.Net.Http.Headers;
using Azure.Core;
using Azure.Identity;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class Dataverse
{
    // Plafond de lignes d'une lecture non déléguée : celui de Power Apps par défaut (paramètre de l'app, 2000 au maximum)
    public const int MaxRows = 500;

    readonly HttpClient _http;
    readonly AppData _data;

    public Dataverse(Uri url, AppData data, TokenCredential? credential = null)
    {
        _data = data;
        _http = new HttpClient(new TokenHandler(credential ?? new DefaultAzureCredential(), $"{url.GetLeftPart(UriPartial.Authority)}/.default"))
        {
            BaseAddress = new Uri($"{url.GetLeftPart(UriPartial.Authority)}/api/data/v9.2/"),
        };
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _http.DefaultRequestHeaders.Add("OData-MaxVersion", "4.0");
        _http.DefaultRequestHeaders.Add("OData-Version", "4.0");
    }

    public ITableStore Store(DataSource source) => new DataverseStore(_http, source, _data);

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
}

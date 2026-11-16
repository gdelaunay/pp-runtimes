// Ressources du front embarquées dans l'assembly (Hosting/WebAssets) : la table fermée répond seule, sans lire le disque.
// Cas sautés quand dist n'est pas embarqué (clone sans npm run build) : WebFact se skippe si WebAssets.HasFront est faux.
using System.Text;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class WebAssetsTests
{
    // Fact qui se déale tout seul quand le front n'est pas embarqué : le build .NET réussit sans dist, rien ne rougit
    sealed class WebFactAttribute : FactAttribute
    {
        public WebFactAttribute()
        {
            if (!WebAssets.HasFront) Skip = "front (dist) non embarqué : lancer npm run build dans frontend/react";
        }
    }

    // GET / sert le vrai index.html du front : du HTML portant la racine React
    [WebFact]
    public void IndexIsHtmlWithRoot()
    {
        var index = WebAssets.Index!;
        Assert.Equal("text/html; charset=utf-8", index.ContentType);
        Assert.Contains("id=\"root\"", Encoding.UTF8.GetString(index.Content));
    }

    // une ressource embarquée sort avec son type de contenu ; sans dépendre d'un nom hashé : on prend ce que la table contient
    [WebFact]
    public void AssetServedWithContentType()
    {
        var path = WebAssets.Paths.First(p => p.EndsWith(".js")); // le bundle du front
        var asset = WebAssets.Find(path)!;
        Assert.EndsWith("text/javascript; charset=utf-8", asset.ContentType);
        Assert.NotEmpty(asset.Content);
    }

    // licences des dépendances du bundle (THIRD-PARTY-NOTICES.md), générées au build du front
    [WebFact]
    public void LicensesServed()
    {
        var licenses = WebAssets.Find("licenses.md")!;
        Assert.Equal("text/plain; charset=utf-8", licenses.ContentType);
        Assert.Contains("## react - ", Encoding.UTF8.GetString(licenses.Content));
    }

    // table fermée : un chemin inconnu, une traversée, ou l'index (servi par /, pas dans la table des ressources) n'ont rien → 404
    [WebFact]
    public void UnknownAndTraversalPathsAreNotInTable()
    {
        Assert.Null(WebAssets.Find("assets/inexistant.js"));
        Assert.Null(WebAssets.Find(@"assets\..\..\index.html"));
        Assert.Null(WebAssets.Find("index.html"));
    }
}

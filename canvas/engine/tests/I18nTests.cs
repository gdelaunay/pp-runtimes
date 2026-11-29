// Langue des messages : français par défaut pour toute la suite hôte, quelle que soit la langue de la machine (les
// tests vérifient les textes de référence, CLI et dev server). Le mécanisme (catalogue, cultures) est testé dans la lib.
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class I18nTests
{
    [ModuleInitializer]
    internal static void French() => CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = new("fr-FR");

    // Une locale par session du runtime de dev, décidée par le navigateur : fr-FR si sa première langue est le
    // français, en-US sinon
    [Theory]
    [InlineData("en-US,en;q=0.9,fr;q=0.8", "en-US")]
    [InlineData("en", "en-US")]
    [InlineData("fr", "fr-FR")]
    [InlineData("fr-CA,fr;q=0.9", "fr-FR")]
    [InlineData("de-DE", "en-US")]
    [InlineData("xx-invalid", "en-US")]
    [InlineData("en;q=0.5,fr", "fr-FR")]
    [InlineData("*", "fr-FR")]
    [InlineData(null, "fr-FR")]
    public void BrowserLanguage(string? header, string expected)
    {
        var http = new DefaultHttpContext();
        if (header != null) http.Request.Headers.AcceptLanguage = header;
        Assert.Equal(expected, DevServer.Language(http).Name);
    }
}

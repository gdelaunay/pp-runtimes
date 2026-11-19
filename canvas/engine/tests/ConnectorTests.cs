// Connecteurs : WADL du .msapr lue en opérations typées, formules refusées au typage, réponses simulées invalides ; appels en
// direct dans l'environnement de PP_CANVAS_CONNECTORS_ENV (Live)
using Azure.Identity;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Testing;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class ConnectorTests
{
    const string Users = "'Utilisateursd’Office365'";

    [Fact]
    public void WadlIsRead()
    {
        var connector = Assert.Single(Fixtures.Load("Connecteurs").Data.Connectors);
        Assert.Equal("Utilisateursd’Office365", connector.Name);
        Assert.Equal("shared_office365users", connector.Api);
        var profile = connector.Operations.Single(o => o.Name == "UserProfileV2");
        Assert.Equal(("GET", "/{connectionId}/codeless/v1.0/users/{id}"), (profile.Method, profile.Path));
        // connectionId : rempli par l'hôte, absent des arguments
        Assert.Equal(["id", "$select"], profile.Params.Select(p => p.Name));
        Assert.True(connector.Operations.Single(o => o.Name == "UpdateMyProfile").Behavior);
        // Corps binaire : un paramètre « body » obligatoire, Content-Type (défaut image/jpeg) optionnel
        var photo = connector.Operations.Single(o => o.Name == "UpdateMyPhoto");
        Assert.Equal([("body", true), ("Content-Type", false)], photo.Params.Select(p => (p.Name, p.Required)));
    }

    // Corps binaire : les octets de l'image passés en data URI ; image introuvable : erreur
    [Fact]
    public async Task BinaryBody()
    {
        var runtime = new Runtime(Fixtures.Load("Connecteurs"));
        var sent = await runtime.EvalAsync(null, Users + ".UpdateMyPhoto(imgPhoto.Image)", true, null);
        Assert.Contains("body: \"data:application/octet-stream;base64,AQID\"", Runtime.Errors(Assert.IsType<ErrorValue>(sent)));
        var missing = await runtime.EvalAsync(null, Users + ".UpdateMyPhoto(Blank())", true, null);
        Assert.Contains("fichier introuvable", Runtime.Errors(Assert.IsType<ErrorValue>(missing)));
    }

    [Theory]
    [InlineData(Users + ".MyProfileV2(\"x\")", "argument")]
    [InlineData(Users + ".UserProfileV2()", "argument")]
    [InlineData(Users + ".SearchUserV2({nope: 1})", "nope")]
    [InlineData(Users + ".SearchUserV2({top: \"x\"})", "top")]
    [InlineData(Users + ".MyProfileV2().absent", "absent")]
    public async Task Rejected(string formula, string message)
    {
        var value = await new Runtime(Fixtures.Load("Connecteurs")).EvalAsync(null, formula, true, null);
        var error = Assert.IsType<ErrorValue>(value);
        Assert.Contains("formule invalide", Runtime.Errors(error));
        Assert.Contains(message, Runtime.Errors(error));
    }

    // Écriture : réservée aux formules d'action
    [Fact]
    public async Task BehaviorOnly()
    {
        var value = await new Runtime(Fixtures.Load("Connecteurs")).EvalAsync(null, Users + ".UpdateMyProfile({aboutMe: \"x\"})", false, null);
        Assert.Contains("formule invalide", Runtime.Errors(Assert.IsType<ErrorValue>(value)));
    }

    // Sans réponse simulée : erreur de la formule, avec les arguments
    [Fact]
    public async Task NotSimulated()
    {
        var value = await new Runtime(Fixtures.Load("Connecteurs")).EvalAsync(null, Users + ".UserProfileV2(\"bob\")", false, null);
        Assert.Contains("appel non simulé (id: \"bob\")", Runtime.Errors(Assert.IsType<ErrorValue>(value)));
    }

    // Toutes les erreurs ensemble, avec le fichier et l'opération
    [Fact]
    public void InvalidDataIsReported()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var connectors = Directory.CreateDirectory(Path.Combine(dir, "tests", "connectors")).FullName;
            File.WriteAllText(Path.Combine(connectors, "office365users.yaml"), """
                Operations:
                  Absente: {}
                  MyProfileV2:
                    Response: { displayName: [a], inconnu: 1, hireDate: demain }
                  UserProfileV2:
                    - Args: { userId: x }
                  UpdateMyProfile:
                    Response: {}
                """);
            File.WriteAllText(Path.Combine(connectors, "Sharepoint.yaml"), "Operations: {}\n");
            var e = Assert.Throws<InvalidDataException>(() => ConnectorData.Load(dir, Fixtures.Load("Connecteurs").Data));
            Assert.Contains("tests/connectors/office365users.yaml, Absente : opération inconnue de Utilisateursd’Office365", e.Message);
            Assert.Contains("tests/connectors/office365users.yaml, MyProfileV2, Response.displayName : valeur simple attendue", e.Message);
            Assert.Contains("tests/connectors/office365users.yaml, MyProfileV2, Response : champ inconnu inconnu", e.Message);
            Assert.Contains("tests/connectors/office365users.yaml, MyProfileV2, Response.hireDate : date", e.Message);
            Assert.Contains("tests/connectors/office365users.yaml, UserProfileV2 : Args : paramètre userId inconnu (id, $select)", e.Message);
            Assert.Contains("tests/connectors/office365users.yaml, UpdateMyProfile : Response : l'opération ne renvoie rien", e.Message);
            Assert.Contains("tests/connectors/Sharepoint.yaml : connecteur Sharepoint absent de l'app", e.Message);
        }
        finally { Directory.Delete(dir, true); }
    }

    // Runtime de l'app de test, connecteurs appelés dans l'environnement
    static async Task<Runtime> LiveRuntime(string fixture)
    {
        var app = Fixtures.Load(fixture);
        var credential = new DefaultAzureCredential();
        var environment = await new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Connectors)!), app.Data, credential).EnvironmentIdAsync();
        return new Runtime(app, [], RunContext.Empty with { Connectors = new ConnectorClient(new Connections(environment, credential)) });
    }

    // Profil du compte et utilisateur inconnu, lus par le service de connecteurs
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task Live()
    {
        var runtime = await LiveRuntime("Connecteurs");
        var profile = await runtime.EvalAsync(null, $"With({{p: {Users}.MyProfile()}}, p.UserPrincipalName & \"|\" & {Users}.UserProfileV2(p.UserPrincipalName, {{'$select': \"displayName\"}}).displayName)", false, null);
        Assert.Matches(@"^.+@.+\|.+$", Assert.IsType<StringValue>(profile).Value);
        var unknown = await runtime.EvalAsync(null, $"{Users}.UserProfileV2(\"absent@{Guid.NewGuid():N}.invalid\")", false, null);
        Assert.Contains("Utilisateursd’Office365.UserProfileV2 : ", Runtime.Errors(Assert.IsType<ErrorValue>(unknown)));
    }

    // Connecteur personnalisé (jsonplaceholder) : paramètre de chemin, record d'optionnels
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task LiveCustom()
    {
        var runtime = await LiveRuntime("ConnecteurPerso");
        var value = await runtime.EvalAsync(null, "PPRuntimeTestAPI.GetUser(1).address.city & \"|\" & CountRows(PPRuntimeTestAPI.ListPosts({userId: 1}))", false, null);
        Assert.Equal("Gwenborough|10", Assert.IsType<StringValue>(value).Value);
    }

    // Corps binaire en direct : une image JPEG de 64 × 64 (bleu), envoyée comme photo du compte
    [LiveFact(LiveFactAttribute.Connectors)]
    public async Task LiveBinary()
    {
        var app = Fixtures.Load("Connecteurs");
        var credential = new DefaultAzureCredential();
        var environment = await new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Connectors)!), app.Data, credential).EnvironmentIdAsync();
        var connector = Assert.Single(app.Data.Connectors);
        var photo = connector.Operations.Single(o => o.Name == "UpdateMyPhoto");
        var body = "data:application/octet-stream;base64," + BluePhoto;
        await new ConnectorClient(new Connections(environment, credential)).InvokeAsync(connector, photo, new Dictionary<string, System.Text.Json.Nodes.JsonNode?> { ["body"] = body });
    }

    const string BluePhoto = "/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMUFRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBT/wAARCABAAEADASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDxeiiiv6VP5yCiiigAooooAKKKKACiiigAooooAKKKKACiiigAooooAKKKKACiiigAooooAKKKKACiiigAooooAKKKKAP/2Q==";
}

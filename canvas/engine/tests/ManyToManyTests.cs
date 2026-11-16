// Relations N-N : chargement des colonnes de chaque côté (Msapr), typage (Types), et associations des données de test (TestData),
// sur la fixture N2N (rapport réel Essais pp ↔ Contacts du schéma Dataverse). Le comportement d'exécution (lecture des lignes
// liées, Relate / Unrelate) est couvert par la suite tests/n2n.yaml, jouée dans TestStudioTests.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Loading;
using PpCanvas.Model;
using PpCanvas.Testing;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class ManyToManyTests
{
    static readonly Guid Essai = Guid.Parse("22222222-2222-2222-2222-222222222222");
    static readonly Guid Anne = Guid.Parse("11111111-1111-1111-1111-111111111111");
    const string Intersect = "pptst_ppessai_contact";

    static CanvasApp App() => Fixtures.Load("N2N");
    static DataSource Source(string name) => App().Data.Sources.Single(s => s.Name == name);
    static Column NtoN(DataSource s) => s.Columns!.Single(c => c.Type == ColumnType.ManyToMany);

    // Une colonne N-N de chaque côté : nom = propriété de navigation, cible = l'autre table, même intersection, sens opposés
    [Fact]
    public void LoadedOnBothSides()
    {
        var essai = NtoN(Source("Essais pp"));
        var contact = NtoN(Source("Contacts"));
        Assert.Equal("Contacts", essai.Display);           // à défaut de nom d'affichage de Studio côté essai, celui de l'autre table
        Assert.Equal("Essais pp", contact.Display);        // nom d'affichage de Studio côté contact
        Assert.Equal(new[] { "pptst_ppessai" }, contact.Targets);
        Assert.Equal(new[] { "contact" }, essai.Targets);
        Assert.Equal(Intersect, essai.NtoN!.Intersect);
        Assert.Equal(essai.NtoN!.Intersect, contact.NtoN!.Intersect);   // rapport partagé
        Assert.True(essai.NtoN.ThisIsEntity1);
        Assert.False(contact.NtoN.ThisIsEntity1);
    }

    // Les rapports vers des tables hors de l'app (subscription, adx_invitation…) ne sont pas navigables : aucune colonne posée
    [Fact]
    public void OnlyNavigableRelationships() =>
        Assert.Single(Source("Contacts").Columns!, c => c.Type == ColumnType.ManyToMany);

    // Typage : la colonne N-N porte le type table de l'autre côté (mêmes champs que la table liée)
    [Fact]
    public void TypedAsTheOtherTable()
    {
        var types = Types.DataSources(App().Data.Sources, new Dictionary<string, OptionSet>());
        // côté essai, « pptst_ppessai_contact » est la table des contacts liés ; côté contact, la table des essais liés
        var fromEssai = (TableType)types["Essais pp"].ToRecord().GetFieldType("pptst_ppessai_contact");
        Assert.Contains("contactid", fromEssai.ToRecord().FieldNames);
        var fromContact = (TableType)types["Contacts"].ToRecord().GetFieldType("pptst_ppessai_contact");
        Assert.Contains("pptst_libelle", fromContact.ToRecord().FieldNames);
    }

    // Données de test : la clé ManyToMany produit une association canonique (Entity1, Entity2) par la table d'intersection
    [Fact]
    public void SeedProducesAssociations()
    {
        TestData.Load(Fixtures.Dir("N2N"), App().Data, out var associations);
        var a = Assert.Single(associations);
        Assert.Equal(Intersect, a.Intersect);
        Assert.Equal((Essai, Anne), (a.One, a.Two));   // E1 (Entity1) ↔ Anne (Entity2)
    }

    // Le suivi des associations en mémoire se lit des deux côtés, dans le sens canonique du rapport
    [Fact]
    public void RegistryIsSharedAcrossSides()
    {
        var registry = new Associations();
        registry.Seed(Intersect, Essai, Anne);
        var fromEssai = new ManyToMany(Intersect, ThisIsEntity1: true, "pptst_ppessai_contact");
        var fromContact = new ManyToMany(Intersect, ThisIsEntity1: false, "pptst_ppessai_contact");
        Assert.Equal([Anne], registry.Linked(fromEssai, Essai));
        Assert.Equal([Essai], registry.Linked(fromContact, Anne));
    }

    // Supprimer une ligne retire ses associations des deux côtés (comme le serveur)
    [Fact]
    public void RemovingARowDropsItsAssociations()
    {
        var registry = new Associations();
        registry.Seed(Intersect, Essai, Anne);
        var fromEssai = new ManyToMany(Intersect, ThisIsEntity1: true, "pptst_ppessai_contact");
        var fromContact = new ManyToMany(Intersect, ThisIsEntity1: false, "pptst_ppessai_contact");
        registry.RemoveRow(fromContact, Anne);
        Assert.Empty(registry.Linked(fromEssai, Essai));
    }

    // Colonne N-N dans la portée de ligne d'une fonction de table : refusée à la compilation, comme Studio (relevé)
    [Theory]
    [InlineData("CountRows(Filter('Essais pp', CountRows(Contacts) > 0))")]
    [InlineData("CountRows(Filter('Essais pp', !IsEmpty(Contacts)))")]
    [InlineData("CountRows(Filter('Essais pp' As e, CountRows(e.Contacts) > 0))")]
    [InlineData("CountIf('Essais pp', CountRows(ThisRecord.Contacts) > 0)")]
    [InlineData("CountRows(Filter(Contacts, CountRows('Essais pp') > 0))")]
    public async Task RefusedInRowScope(string formula)
    {
        var runtime = new Runtime(App());
        await runtime.StartAsync();
        var error = Assert.IsType<ErrorValue>(await runtime.EvalAsync(null, formula, false, null));
        Assert.EndsWith("La colonne spécifiée n'est pas accessible dans ce contexte.", Runtime.Errors(error));
    }

    // Sur un enregistrement, elle reste lisible
    [Fact]
    public async Task ReadableOnARecord()
    {
        var runtime = new Runtime(App());
        await runtime.StartAsync();
        Assert.IsNotType<ErrorValue>(await runtime.EvalAsync(null, "CountRows(First('Essais pp').Contacts)", false, null));
    }
}

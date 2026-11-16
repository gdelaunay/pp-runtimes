// Données de test (tests/data) et réglages (tests/_runtime.yaml) lus par TestLoader
using PpCanvas.Model;
using PpCanvas.Testing;

namespace PpCanvas.Tests;

public class TestDataTests
{
    [Fact]
    public void RowsAreTyped()
    {
        var app = Fixtures.Load("Donnees");
        var data = TestData.Load(Fixtures.Dir("Donnees"), app.Data);
        var projets = app.Data.Sources.Single(s => s.Name == "Projets pp");
        var taches = app.Data.Sources.Single(s => s.Name == "Tâches pp");
        var lookup = taches.Columns!.Single(c => c.Type == ColumnType.Lookup &&c.Targets is [var t] && t == projets.LogicalName).Name;

        var alpha = data["Projets pp"][0];
        var beta = data["Projets pp"][1];
        Assert.IsType<Guid>(alpha[projets.PrimaryKey!]);
        Assert.Equal(new DateTime(2026, 11, 1), alpha["pptst_datedebut"]);
        // Choix par libellé ou par valeur Dataverse, choix multiple en liste de libellés
        Assert.Equal("Actif", alpha["pptst_statut"]);
        Assert.IsType<string>(beta["pptst_statut"]);
        Assert.Equal(["A", "C"], (IEnumerable<string>)alpha["pptst_tags"]);
        // CSV : cellule entre guillemets ; lookup par le nom principal de la ligne visée
        Assert.Equal("Relire, corriger", data["Tâches pp"][1]["pptst_titre"]);
        Assert.Equal(alpha[projets.PrimaryKey!], data["Tâches pp"][1][lookup]);
        Assert.Equal(beta[projets.PrimaryKey!], data["Tâches pp"][2][lookup]);
    }

    // Toutes les erreurs ensemble, avec le fichier et la ligne
    [Fact]
    public void InvalidDataIsReported()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var data = Directory.CreateDirectory(Path.Combine(dir, "tests", "data")).FullName;
            File.WriteAllText(Path.Combine(data, "Projets.yaml"), "Table: Projets pp\nRecords:\n  - Nom: Alpha\n    Statut: Inconnu\n    Couleur: abc\n");
            File.WriteAllText(Path.Combine(data, "pptst_pptache.csv"), "pptst_titre,pptst_projet\nÉcrire,Gamma\n");
            File.WriteAllText(Path.Combine(data, "Absente.yaml"), "Records: []\n");
            var e = Assert.Throws<InvalidDataException>(() => TestData.Load(dir, Fixtures.Load("Donnees").Data));
            Assert.Contains("tests/data/Projets.yaml:3 : Statut : choix inconnu « Inconnu »", e.Message);
            Assert.Contains("tests/data/Projets.yaml:3 : Couleur : colonne inconnue", e.Message);
            Assert.Contains("tests/data/pptst_pptache.csv:2 : pptst_projet : aucune ligne de Projets pp pour Gamma", e.Message);
            Assert.Contains("tests/data/Absente.yaml : table Absente absente de l'app", e.Message);
        }
        finally { Directory.Delete(dir, true); }
    }

    // Liste SharePoint : clé numérique, colonne record par sa valeur ou ses champs
    [Fact]
    public void ListRows()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var data = Directory.CreateDirectory(Path.Combine(dir, "tests", "data")).FullName;
            File.WriteAllText(Path.Combine(data, "Voitures.yaml"),
                "Table: test_transformation_Voitures\nRecords:\n  - Id: x\n    cr96f_moteur: { Valeur: Diesel }\n  - cr96f_moteur: Diesel\n");
            var app = Fixtures.Load("SharePoint");
            var e = Assert.Throws<InvalidDataException>(() => TestData.Load(dir, app.Data));
            Assert.Contains("tests/data/Voitures.yaml:3 : ID : nombre attendu", e.Message);
            Assert.Contains("tests/data/Voitures.yaml:3 : cr96f_moteur : champ Valeur inconnu (Value)", e.Message);
            File.WriteAllText(Path.Combine(data, "Voitures.yaml"), "Table: test_transformation_Voitures\nRecords:\n  - cr96f_moteur: Diesel\n  - Id: 7\n");
            var rows = TestData.Load(dir, app.Data)["test_transformation_Voitures"];
            Assert.Equal(8.0, rows[0]["ID"]);
            Assert.Equal("Diesel", ((IReadOnlyDictionary<string, object>)rows[0]["field_8"])["Value"]);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void RuntimeSettings()
    {
        var app = Fixtures.Load("Runtime");
        var context = TestLoader.Load(Fixtures.Dir("Runtime"), app).Context;
        Assert.Equal("Ana Test", context.User["FullName"]);
        Assert.Equal("demo", context.Params["mode"]);
    }
}

# CLI et tests de l'hôte

`pp-canvas-runtime` : la ligne de commande qui joue les suites Test Studio d'une app, et les tests du code d'hôte (données réseau, runtime de dev, dépôt de fichiers). Le moteur, la lecture de `tests/` et l'exécution des suites viennent de la lib [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/testing.md). [Retour](README.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Program.cs` | CLI `pp-canvas-runtime test` / `dev` / `--version` |
| `Apps.cs` | un chemin → l'app typée et ses tests, contexte branché ([données](data.md#brancher-les-ports)) |
| `Testing/JUnitReport.cs` | rapport JUnit |
| `I18n.cs` | catalogue de messages de l'hôte, additionné à celui de la lib |

## CLI

`pp-canvas-runtime test <dossier> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>]` — `dev` : [hosting](hosting.md). `--env` et `--dataverse` : exclusifs (code 2).

1. `Apps.LoadAsync` : chargement et typage par la lib, données de test et réponses simulées, puis les sources en direct si l'option est donnée.
2. `--dataverse` : un `Dataverse` seul, sans jeton sur une adresse locale (Dataworld) ; les tables Dataverse viennent de la source, les sources tabulaires restent en mémoire.
3. `--env` : `DefaultAzureCredential`, tables et sources tabulaires lues, connecteurs appelés en direct ([données](data.md)).
4. `TestRunner.RunAsync`, puis `JUnitReport.Write` si `--junit`.
5. Sortie console : une ligne par cas (✓, ✗ avec étape et message, `-` ignoré), une ligne par suite, puis les totaux.

Code de sortie : 0 tout réussi ; 1 un cas ou `OnTestSuiteComplete` en échec ; 2 usage, chargement ou écriture du rapport (`IOException`, `InvalidDataException`, accès, HTTP, authentification, JSON).

En mode direct, une ligne prévient sur `stderr` (`mode direct : écritures réelles sur <url>`) : toute app ouverte agit avec les droits de l'utilisateur, sans demande de consentement.

## Rapport JUnit

`Write(suites, chemin)` (dossier créé) / `Build`. Une `<testsuite>` par suite, un `<testcase>` par cas (`classname` = suite), `<failure>` (étape et message), `<skipped>`, `<system-out>` (`Trace :`, `Notify :`, `Launch :`). Échec de `OnTestSuiteComplete` : cas `OnTestSuiteComplete` en `<error>`. Caractères interdits en XML 1.0 retirés.

## Langue des messages

Le mécanisme (`T`, cultures, `PP_LANG`) vit dans la lib : elle lit la langue du terminal au premier message, l'hôte n'appelle rien. L'hôte additionne son catalogue au démarrage : `I18n.AddCatalog` sur son `en.json` embarqué (`Program.cs`), qui porte les textes de la CLI et du runtime de dev — le français reste la clé, l'anglais la traduction. `node scripts/i18n-test.mjs` vérifie que chaque texte des deux briques (hôte canvas, front) est traduit ; `--write` ajoute les manquants à `""`.

## Tests de l'hôte

`engine/tests/` (xUnit, assembly `PpCanvas.Tests`, `InternalsVisibleTo` de la lib), messages en français quelle que soit la langue de la machine (`I18nTests`). **Les apps de test ne sont plus dans ce dépôt** : `fixtures/apps` et `fixtures/libraries` viennent du paquet de contenu `Pp.Canvas.Fixtures`, copié dans le dossier de sortie (`Fixtures.Dir`, `Fixtures.Load`).

| Fichier | Couvre |
|---|---|
| `CliTests` | codes de sortie de la CLI (usage, chargement, version, app sans tests) |
| `DevSessionTests` | messages du runtime de dev : écran de démarrage (avec `focus`), saisie, clic, cible inconnue, médias ; sessions qui partagent les types d'une app, pas son état |
| `DevServerTests` | garde-fou d'origine : boucle locale seule, front de développement admis |
| `AppRegistryTests` | ouverture d'une app par son chemin (id, chargement unique, rechargement, fermeture), explorateur de dossiers (`Folders`) |
| `UploadTests` | dépôt d'un `.msapp` : mêmes octets → même app, octets invalides refusés |
| `WebAssetsTests` | front embarqué servi par le runtime de dev : `index.html`, type de contenu d'une ressource, `licenses.md`, chemin inconnu et traversée hors table — sauté si `dist` n'est pas embarqué (`WebFact`) |
| `FileTests` | dépôt de fichiers d'une app (`AddMedia`, `Attachments`) et URL que l'hôte leur donne |
| `MsappTests` | le chemin de la CLI sur un `.msapp` sans `tests/` : contexte vide. La lecture des archives est testée dans la lib |
| `DataverseStoreTests` | requêtes de Dataverse sur un faux serveur : pages de lecture, forme des écritures relevée au player (lookup vidé dans un seul `PATCH`, `@odata.bind`) |
| `ConnectorTests` | connecteurs simulés d'après la WADL d'une fixture ; refus au typage ; `Live*` en direct (lecture seule) |
| `DataverseTests` | tables en direct : lecture, écritures (dont lookup vidé sur une ligne recréée par l'upsert), refus, mêmes requêtes que la mémoire, colonne image |
| `DataverseN2NTests` | relations N-N en direct (Dataworld) : lecture par navigation des deux côtés, `Relate` / `Unrelate`, doublon et absente sans erreur, ligne introuvable |
| `SharePointTests` | liste SharePoint ; en direct : délégation égale à la mémoire, écritures sur une ligne supprimée entre-temps |
| `TabularTests` | SQL Server, Excel, colonnes tableau, en direct |
| `JUnitReportTests` | rapport : comptes, issues, sorties, échec de suite, caractères interdits |
| `I18nTests` | français de référence des textes d'hôte, langue du navigateur (`Accept-Language`) |

**Tests en direct** : attribut `LiveFact(variable)`, ignorés si la variable est absente. Ils comparent les lignes et agrégats de la source réelle à ceux du magasin en mémoire de la lib — c'est ce qui garantit que la sémantique simulée reste celle de la source. Ils appellent de vrais services ou Dataworld, et sortent donc de la CI par défaut. Les suites `Dataverse*` se jouent en local, contre une instance Dataworld que le développeur lance lui-même depuis [pp-dataworld](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld).

| Variable | Suite | Environnement requis |
|---|---|---|
| `PP_CANVAS_ENV` | `DataverseTests` | tables de la fixture `Donnees` (solution `pptst_`) et ligne `DATA-001` : `dataworld serve …/fixtures/apps/Donnees/Donnees.msapr --db :memory: --data <pp-dataworld>/tests/fixtures/data` (graine du [dépôt](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld)) |
| `PP_CANVAS_ENV` | `DataverseN2NTests` | rapport N-N de `N2N` et son seed (essai `E1` ↔ contact `Anne`) : `dataworld serve …/fixtures/apps/N2N/N2N.msapr --db :memory: --data …/fixtures/apps/N2N/tests/data` |
| `PP_CANVAS_CONNECTORS_ENV` | `ConnectorTests`, `SharePointTests`, `TabularTests` | connexions actives Office 365 Users et PP Runtime Test API (solution `PPRuntimeTests`) ; liste `test_transformation_Voitures` (SharePoint) ; connexions de la fixture `Tabulaire` (SQL Server, Excel) |
| `PP_CANVAS_SHAREPOINT_SITE`, `PP_CANVAS_SQL_SERVER` | `SharePointTests`, `TabularTests` | fixtures anonymisées (`contoso`) : URL réelle du site SharePoint et hôte réel du serveur SQL, remis dans le jeu de données des sources (`LiveSource`) |

`PP_CANVAS_ENV` ne porte qu'une URL pour deux suites qui visent deux apps : `serve` accepte plusieurs `.msapr` (les schémas fusionnent), mais les données initiales ne se chargent qu'une fois, depuis un seul `--data`. Les suites se passent donc l'une après l'autre, chacune sur son instance (`dotnet test canvas/engine --filter FullyQualifiedName~DataverseN2NTests`).

## Étendre

- Option de la CLI : `Program.cs` (lecture, options connues par commande) ; effet sur le contexte : `Apps.LoadAsync` et [données](data.md).
- Nouveau champ de rapport : `JUnitReport` (le type de résultat vient de la lib).
- Nouveau comportement d'hôte : un test dans `engine/tests/` ; s'il a besoin d'une **app**, la fixture se modifie dans le dépôt de la lib, ici seulement `Fixtures.cs` (commentaire) et la ligne du tableau ci-dessus.
- Nouvelle traduction : `T($"…")` dans le code, puis `node scripts/i18n-test.mjs --write` et la traduction dans le `en.json` de la brique.

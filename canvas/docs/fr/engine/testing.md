# Tests et CLI

Lecture de `tests/` d'une app, exécution des suites Test Studio, rapport, CLI. Puis les tests du moteur lui-même. [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Program.cs` | CLI `pp-canvas test` |
| `Testing/TestLoader.cs` | `tests/*.yaml`, `_app.yaml`, `_runtime.yaml` → `AppTests` |
| `Testing/TestData.cs` | `tests/data/*` → lignes par table |
| `Testing/ConnectorData.cs` | `tests/connectors/*.yaml` → `SimulatedConnectors` |
| `Testing/TestRunner.cs` | exécution des suites et des cas |
| `Testing/JUnitReport.cs` | rapport JUnit |

## CLI (`Program.cs`)

`pp-canvas test <dossier> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>]` — la commande `dev` du même `Program.cs` : [hosting](hosting.md). `--env` et `--dataverse` : exclusifs (code 2).

1. `AppLoader.Load`, `TestLoader.Load`.
2. `--dataverse` : `Dataverse` seul. `RunContext.Store` rend la table Dataverse, `null` pour une source `Tabular` (reste en mémoire) ; connecteurs simulés. Adresse locale : sans jeton (Dataworld, `database/`).
3. `--env` : `DefaultAzureCredential`, `Dataverse`, puis `Connections` si l'app a des connecteurs ou des tables tabulaires. `RunContext.Store` : `TabularStore` pour une source `Tabular`, sinon `dataverse.Store` ; `RunContext.Connectors` : `ConnectorClient`.
4. `TestRunner.RunAsync`, `JUnitReport.Write` si `--junit`.
5. Sortie console : une ligne par cas (✓, ✗ avec étape et message, `-` ignoré), puis totaux.

Code de sortie : 0 tout réussi ; 1 un cas ou `OnTestSuiteComplete` en échec ; 2 usage, chargement ou écriture du rapport (`IOException`, `InvalidDataException`, accès, HTTP, authentification).

Langue des messages : `PP_LANG` (`fr`, `en`), sinon celle du système ; anglais si ce n'est pas le français ([conventions](../engine.md#conventions)).

## AppTests

`AppTests(Properties, Suites, Context)` : `Properties` = `_app.yaml` (`OnTestCaseStart`, `OnTestCaseComplete`, `OnTestSuiteComplete`) ; `Suites` : `TestSuite(Id, Name, Description, Cases)` ; `TestCase(Id, Name, Description, Steps)` ; `TestStep(Description, Formula)` ; `Context` : `RunContext` ([runtime](runtime.md#runcontext)).

`TestLoader.Load` : sans dossier `tests/` : suites vides. Une suite par `*.yaml` (hors `_app` et `_runtime`), clé `Suite` obligatoire ; `Id` à défaut le nom. Étape : formule seule, ou `{ Description, Formula }`. `_runtime.yaml` : clés `User` (`FullName`, `Email`, `Image`, `EntraObjectId`) et `Params`, valeurs simples ; clé inconnue : erreur. Données : `TestData.Load` et `ConnectorData.Load`.

## Données de test

`TestData.Load(appDir, data)` : `tests/data/*.yaml|yml|csv` (fichiers `_…` ignorés), un fichier par table.

- **Table** : clé `Table` du YAML, sinon nom du fichier ; nom, nom logique ou jeu d'entités, sans tenir compte de la casse.
- **Colonne** : nom dans les formules, nom logique, nom d'affichage, ou nom logique sans préfixe d'éditeur (`Code` → `pptst_code`) (`FindColumn`).
- **YAML** : `Table` (facultatif), `Records` ; `Id` fixe la clé (GUID Dataverse, nombre pour une liste) ; `ManyToMany` : les associations N-N, par relation (`{ relation: [lignes] }`).
- **CSV** : séparateur `,` ou `;` (détecté sur l'en-tête), guillemets, UTF-8 avec ou sans BOM ; cellule vide : colonne absente ; `null` : vide.
- **Conversion** (`Convert`, `Option`, `Fields`) selon `Column.Type` : choix par libellé ou valeur (Oui/Non : aussi `true` / `false`), choix multiple en liste (CSV : `A;C`), date-heure sans fuseau telle quelle, colonne record par `Value` seule ou `{ champ: valeur }`, colonne table en liste de records.
- **Lookups** : résolus une fois toutes les lignes lues : GUID, valeur du nom principal, ou `{ colonne: valeur }` ; la cible doit être dans les données (une seule ligne).
- **Associations N-N** (`ManyToMany`) : résolues elles aussi après lecture de toutes les lignes. La relation est désignée par le nom de la colonne de relation (navigation / schéma / intersection, avec ou sans préfixe) ou par le nom logique de la table de l'autre côté (s'il n'y a qu'une relation vers elle, sinon : ambiguïté) ; les lignes associées se désignent comme un lookup. Chaque association résolue devient un `SeedAssociation` (table d'intersection, paire canonique Entity1 / Entity2), rendu par la surcharge `Load(appDir, data, out associations)` et repris par `TestLoader` dans `RunContext.Associations` (peuplement du suivi en mémoire au `Reset`).
- **Clé** : générée si absente (GUID ; liste : numéro suivant le plus grand, dans l'ordre des fichiers).
- Toutes les erreurs sont levées ensemble : `Données de test invalides :` + une ligne par erreur (fichier, ligne, colonne).

## Réponses simulées

`ConnectorData.Load(appDir, data)` : `tests/connectors/*.yaml` (fichiers `_…` ignorés), un fichier par connecteur : `Connector` (nom dans l'app ou de l'API, défaut : nom du fichier), `Operations` : une opération = un cas ou une liste de cas `{ Args?, Response?, Error? }`. Vérifié d'après la WADL de l'app : opération, paramètres de `Args`, `Response` converti (`Json`) vers le type de la réponse (texte, nombre, booléen, date, record, table ; objet non typé : valeurs devinées). Erreurs levées ensemble.

## TestRunner

`new TestRunner(app, tests, verify?)` : `Runtime(app, scripts, context)` où `scripts` = formules des étapes + propriétés de `_app.yaml` (elles participent à l'inférence : `Set` dans une étape). `Locals` : `OnTestCaseComplete` voit `TestCaseResult`, `OnTestSuiteComplete` voit `TestSuiteResult` (champs de la doc Microsoft). `verify` : `Runtime.Verify` ([runtime](runtime.md#réactivité)), écarts dans `Inconsistencies`.

**`RunCaseAsync`** :

1. `Runtime.Reset()`.
2. Cas sans étape : `Skipped`.
3. `StartAsync` (échec : `démarrage de l'app : …`), `OnTestCaseStart`, puis chaque étape ; après chacune, `AdvanceTimersAsync`. Arrêt à la première erreur ou au premier `Assert` faux (`Failure`) ; `failedStep` = numéro (1-based).
4. `OnTestCaseComplete` avec `TestCaseResult` ; son erreur fait échouer un cas qui avait réussi.
5. `CaseReport(Id, Name, Status, Step, Message, Duration, Traces, Notifications, Launches)`.

**`RunAsync`** : suites dans l'ordre, puis `OnTestSuiteComplete` (erreur : `SuiteReport.Error`).

## JUnitReport

`Write(suites, chemin)` (dossier créé) / `Build`. Une `<testsuite>` par suite, un `<testcase>` par cas (`classname` = suite), `<failure>` (étape et message), `<skipped>`, `<system-out>` (`Trace :`, `Notify :`, `Launch :`). Échec de `OnTestSuiteComplete` : cas `OnTestSuiteComplete` en `<error>`. Caractères interdits en XML 1.0 retirés.

## Tests du moteur

`engine/tests/` (xUnit, `PpCanvas.Tests`), messages en français quelle que soit la langue de la machine (`I18nTests`). Apps de test : `fixtures/apps/` (`Fixtures.Load`, `Fixtures.Dir`) ; bibliothèques de composants : `fixtures/libraries/` (`<appDir>/../../libraries` depuis une app de test). `fixtures/apps/` compte 12 apps dépaquetées, un `.msapp` seul (`Packaged/Runtime.msapp`), un dossier d'export classique (`Exportee`) et son `.zip` (`Exportee.zip`).

| App | Origine / contenu |
|---|---|
| `Runtime` | écrite pour le moteur : saisie, collections, navigation, contexte, galeries, formulaires, listes de choix, composants, timers, fonctions canvas ; son `Accueil.OnVisible` joue `SetFocus(txtNom)`, ce qui exerce le champ `focus` du lot |
| `Donnees` | tables Dataverse et données de test, écritures, `Errors`, `Defaults`, `DataSourceInfo`, `Validate` |
| `TestStudio` | suites multiples, `_app.yaml` |
| `Dataverse` | tables et choix, composant d'une bibliothèque absente des fixtures (instance opaque) |
| `N2N` | relation N-N réelle Essais pp ↔ Contacts : chargement des deux côtés, données de test avec `ManyToMany`, suite mémoire (lecture liée, `Relate` / `Unrelate`, ligne introuvable, association déjà présente ou absente) |
| `Connecteurs` | Office 365 Users, réponses simulées |
| `ConnecteurPerso` | connecteur personnalisé, réponses simulées |
| `SharePoint` | liste SharePoint, données de test |
| `Tabulaire` | SQL Server, Excel, liste SharePoint (choix et personnes multiples, recherche) |
| `Themes` | thèmes modernes : les entrées de `References/ModernThemes.json` relevées sur sept exports d'app (verrou, torsion et dynamisme extrêmes, teinte retouchée, `RedTheme`), un écran dont les contrôles rendent les défauts du catalogue qui citent `App.Theme` ([calcul](../fluent-theme-calcul.md#apps-de-relevé)) |
| `Reactive` | layout Réactif (`DocumentLayoutScaleToFit` à false) : `App.Width/Height` suivent la taille rapportée par l'hôte |
| `Carre` | layout Fixe carré (800 × 800) : `Screen.Orientation` et `Screen.Size` à l'égalité de deux seuils |
| `Packaged`, `Exportee`, `Exportee.zip` | les trois formes d'app empaquetée : `.msapp` seul (archive de `Runtime`), dossier d'export et son `.zip` — aucune ne porte `tests/` ni `libraries/` |

| Fichier de tests | Couvre |
|---|---|
| `TestStudioTests` | statut attendu de chaque cas des apps ; cache des valeurs vérifié tout au long (`CacheMatchesFullEvaluation`) |
| `RecalcTests` | valeurs envoyées à l'UI à l'écoute, coût d'une action en évaluations, cible choisie par `SetFocus` (classique atteignable, dernier appel gagne, galerie et `-1` et autre écran : sans lot), effets sur le navigateur (URL de `Launch`, ordre, lot de l'action), données de `SaveData` gardées par le navigateur et relues au type de la collection |
| `DevSessionTests` | messages du runtime de dev : écran de démarrage (avec `focus`), saisie, clic, cible inconnue, médias ; sessions qui partagent les types d'une app, pas son état |
| `WebAssetsTests` | front embarqué servi par le runtime de dev (`Hosting/WebAssets`) : `index.html` (HTML portant `id="root"`), type de contenu d'une ressource, `licenses.md`, chemin inconnu et traversée hors table — sauté si `dist` non embarqué (cas `WebFact`) |
| `LoaderTests` | éléments, tables, choix, erreurs de chargement |
| `MsappTests` | les formes empaquetées : `.msapp` lu tel quel, dossier d'export, `.zip`, refus (archive sans `Src`, YAML invalide, `.zip` selon son contenu) |
| `AppRegistryTests` | ouverture d'une app par son chemin (id, chargement unique, rechargement, fermeture) et explorateur de dossiers (`Folders`) |
| `UploadTests` | dépôt d'un `.msapp` : mêmes octets → même app, octets invalides refusés |
| `TypingTests` | formules refusées au typage |
| `TestDataTests` | données de test, erreurs |
| `ConnectorTests` | connecteurs simulés ; `Live*` en direct (lecture seule) |
| `DataverseTests` | tables en direct : lecture, écritures (dont lookup vidé sur une ligne recréée par l'upsert), refus, mêmes requêtes que la mémoire, colonne image (`SourceImage` : Dataverse seulement, sans objet sur Dataworld) |
| `DataverseStoreTests` | requêtes d'écriture sur un faux serveur : lookup vidé dans un seul `PATCH` (`_<lookup>_value: null`, `AutoDisassociate`), lookup posé par `@odata.bind` |
| `ManyToManyTests` | N-N hors exécution : colonnes posées des deux côtés, typage (table de l'autre côté), associations des données de test, suivi mémoire partagé |
| `DataverseN2NTests` | N-N en direct (Dataworld) : lecture par navigation des deux côtés, `Relate` / `Unrelate`, doublon et absente sans erreur, ligne introuvable |
| `SharePointTests` | liste ; en direct : `DelegationMatchesMemory`, `MissingRowWrites` (`Patch` et `Remove` d'une ligne supprimée entre-temps) |
| `TabularTests` | SQL Server, Excel, colonnes tableau en direct |
| `DelegationTests` | 600 lignes en mémoire : filtre, recherche, tri, comptage, agrégats délégués, reste plafonné |
| `NotificationTests` | notification d'une écriture en échec |
| `ThemeTests` | rampe de chaque thème contre les relevés au player, `PrimaryForeground`, réglages lus dans l'archive, thèmes en globaux, valeurs publiées et publication au changement du thème actif |
| `JUnitReportTests` | rapport |
| `I18nTests` | langue des messages : français de référence, anglais du catalogue, repli sur le français, messages du moteur et de Power Fx dans la langue de la session, langue du navigateur (`Accept-Language`) |

**Tests en direct** : attribut `LiveFact(variable)`, ignorés si la variable est absente. Chemins depuis la racine du dépôt.

| Variable | Suite | Environnement requis |
|---|---|---|
| `PP_CANVAS_ENV` | `DataverseTests` | tables de `Donnees` (solution `pptst_`) et ligne `DATA-001` : `dataworld serve canvas/engine/tests/fixtures/apps/Donnees/Donnees.msapr --db :memory: --data database/tests/fixtures/data` |
| `PP_CANVAS_ENV` | `DataverseN2NTests` | rapport N-N de `N2N` et son seed (essai `E1` ↔ contact `Anne`) : `dataworld serve canvas/engine/tests/fixtures/apps/N2N/N2N.msapr --db :memory: --data canvas/engine/tests/fixtures/apps/N2N/tests/data` |
| `PP_CANVAS_CONNECTORS_ENV` | `ConnectorTests`, `SharePointTests`, `TabularTests` | connexions actives Office 365 Users et PP Runtime Test API (solution `PPRuntimeTests`) ; liste `test_transformation_Voitures` (SharePoint) ; connexions de l'app `Tabulaire` (SQL Server, Excel) |
| `PP_CANVAS_SHAREPOINT_SITE`, `PP_CANVAS_SQL_SERVER` | `SharePointTests`, `TabularTests` | fixtures anonymisées (`contoso`) : URL réelle du site SharePoint et hôte réel du serveur SQL, remis dans le jeu de données des sources (`LiveSource`) |

Les tests en direct comparent les lignes et agrégats de la source réelle à ceux du `MemoryStore` : ils garantissent que la sémantique en mémoire reste celle de la source.

`PP_CANVAS_ENV` ne porte qu'une URL pour deux suites qui visent deux apps : `serve` accepte plusieurs `.msapr` (les schémas fusionnent), mais les données initiales ne se chargent qu'une fois, depuis un seul `--data`, et les deux seeds ne vivent pas au même endroit. Les suites se passent donc l'une après l'autre, chacune sur son instance (`dotnet test engine --filter FullyQualifiedName~DataverseN2NTests`).

## Étendre

- Nouveau fichier ou clé dans `tests/` : `TestLoader` (suites, `_runtime`), `TestData` (données), `ConnectorData` (réponses).
- Nouveau champ de rapport : `CaseReport`, `Program` (console), `JUnitReport`.
- Nouveau comportement testé : un cas Test Studio dans une app de `fixtures/apps` + son statut attendu dans `TestStudioTests` ; nouvelle app = nouveau dossier + ligne ci-dessus ; nouveau composant de bibliothèque = `fixtures/libraries/<Lib>/Src/Components/`.

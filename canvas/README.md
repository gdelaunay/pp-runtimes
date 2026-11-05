# Runtime canvas

Exécution locale des canvas apps Power Apps, hors cloud Microsoft, sur l'interpréteur Power Fx open source (MIT, `Microsoft.PowerFx.Core`, `Interpreter` et `Json` 1.8.1). Aujourd'hui : chargement d'une app, typage de ses formules, exécution de ses tests Test Studio, sans rendu. La suite : [ROADMAP.md](ROADMAP.md).

| Dossier | Rôle |
|---|---|
| `engine/` | moteur C# (.NET 10) et CLI `pp-canvas` |
| `reference/` | catalogue des contrôles (types et défauts des propriétés), extrait de la doc Microsoft par pp-toolkit, embarqué dans le moteur |
| `frontend/` | rendu des contrôles modernes (Fluent), à venir : [plan](frontend/README.md) |

## Utilisation

Prérequis : SDK .NET 10.

```
dotnet run --project engine/src -- test <dossier de l'app>                    # joue les tests Test Studio de l'app
dotnet run --project engine/src -- test <dossier de l'app> --junit <fichier>  # et écrit leur rapport JUnit
dotnet run --project engine/src -- test <dossier de l'app> --env <url>        # tables Dataverse et connecteurs en direct
dotnet test engine                                                            # tests du moteur lui-même
```

Une app est un dossier `Src/*.pa.yaml` (sources de Studio), avec en option son `*.msapr` (sources de données) et ses tests (format : `docs/tests.md` de pp-toolkit) :

| Fichier | Contenu |
|---|---|
| `tests/*.yaml` | une suite par fichier |
| `tests/_app.yaml` | propriétés globales : `OnTestCaseStart`, `OnTestCaseComplete`, `OnTestSuiteComplete` |
| `tests/_runtime.yaml` | exécution locale : `User` (`FullName`, `Email`, `Image`, `EntraObjectId`) et `Params` (valeurs de `Param(nom)`) |
| `tests/data/*.yaml`, `*.csv` | lignes des tables Dataverse au début de chaque cas, au format de `pp data` (`docs/data.md` de pp-toolkit) ; sans fichier, tables vides |
| `tests/connectors/*.yaml` | réponses simulées des connecteurs ; sans fichier, tout appel est en erreur |

Données de test : un fichier par table (nom du fichier ou clé `Table` : nom dans l'app, nom logique ou jeu d'entités). Colonnes par nom d'affichage, nom logique ou nom logique sans préfixe (`Code` → `pptst_code`) ; choix par libellé ou valeur (Oui/Non : aussi `true` / `false`), choix multiple en liste (CSV : `A;C`) ; lookup par GUID, nom principal ou `{ colonne: valeur }` de la ligne visée, qui doit être dans les données ; clé primaire par `Id` (YAML) ou colonne `<table>id`, générée sinon. Colonnes image, fichier et non typées : non prises en charge.

Réponses simulées : un fichier par connecteur, vérifié d'après la description du connecteur dans le `.msapr` (opérations, paramètres, types des réponses). Chaque opération a un cas, ou une liste de cas : le premier dont `Args` correspond aux arguments passés (sans `Args` : tout appel) donne sa réponse (`Response`, absente : réponse vide) ou une erreur (`Error`). Un appel sans cas est en erreur, avec ses arguments.

```yaml
# tests/connectors/Office365Users.yaml
Connector: office365users          # nom dans l'app, ou de l'API ; défaut : nom du fichier
Operations:
  MyProfileV2:
    Response: { displayName: Alice Martin, mail: alice@contoso.com }
  UserProfileV2:
    - Args: { id: bob@contoso.com }
      Response: { displayName: Bob Durand }
    - Error: Utilisateur introuvable
```

Code de sortie : 0 si tous les cas réussissent, 1 si un cas échoue, 2 si l'app ou ses tests ne se chargent pas (YAML invalide, données de test ou réponses simulées qui ne correspondent pas à l'app : fichier et ligne ou opération indiqués), ou si le rapport JUnit ne s'écrit pas.

En direct (`--env https://<org>.crm.dynamics.com`) : les tables Dataverse de l'app sont lues dans cet environnement (Web API) au lieu des données de test, à chaque cas (500 lignes au plus sans délégation), et les écritures y sont faites (`Patch`, `Collect`, `Remove`, `Relate`…). Les données ne sont pas remises à zéro entre les cas : des tests en direct créent leurs propres lignes et les suppriment. Écriture refusée par le serveur : erreur `ErrorKind.Sync` avec son message, dans `Errors`. Les connecteurs y sont appelés au lieu des réponses simulées, avec une connexion active de l'environnement, comme Power Apps. Authentification : session `az` en dev, utilisateur d'application en CI (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`, comme `DefaultAzureCredential`).

Rapport JUnit (`--junit`), pour la CI : une suite Test Studio par `<testsuite>`, un cas par `<testcase>` (`classname` : la suite, `time` : durée du cas), `<failure>` pour un cas en échec (étape et message, comme à la console), `<skipped>` pour un cas ignoré ; traces (`Trace`), notifications (`Notify`) et `Launch` du cas dans `<system-out>`. Un échec de `OnTestSuiteComplete` y figure comme un cas `OnTestSuiteComplete` en `<error>`. Dossier du fichier créé au besoin ; pas de rapport si l'app ne se charge pas.

## Architecture

Une couche par dossier de `engine/src/` :

| Dossier | Rôle |
|---|---|
| `Model/` | app chargée : éléments (App, écrans, composants, contrôles) et leurs formules, sources de données (colonnes, contraintes, défauts), connecteurs (`Connector` : opérations, paramètres, types), enums |
| `Loading/` | lecture de l'app : `Src/*.pa.yaml` (YamlDotNet), `.msapr` (tables Dataverse, choix, thèmes ; connecteurs : `Wadl`), catalogue des contrôles |
| `Typing/` | ce que Studio ajoute au moteur : fonctions canvas (`CanvasLibrary`), Self/Parent, `Filter` multi-conditions et `Distinct` (`StudioEngine`), types du catalogue et de Dataverse (`Types`), opérations des connecteurs (`ConnectorFunction`), inférence des types (`AppTypes`) |
| `Execution/` | `Runtime` : état, évaluation des formules, fonctions canvas à effets ; contrôles (`Runtime.Controls` : saisie et listes de choix, `Runtime.Galleries`, `Runtime.Forms`, `Runtime.Components`, `Runtime.Timers`) ; tables Dataverse (`Runtime.Data`) et délégation (`Runtime.Delegation`) ; connecteurs (`Runtime.Connectors`) ; modifications de tables (`Runtime.Tables`) ; autres fonctions canvas (`Runtime.Functions`) ; réécritures pour le moteur standard (`FormulaRewriter`) |
| `Data/` | sources des lignes des tables Dataverse : interface (`ITableStore`, refus d'une écriture : `RejectedException`, requête déléguée : `TableQuery`), en mémoire (`MemoryStore`), Dataverse en direct (`Dataverse` : connexion, `DataverseStore` : une table, lecture et écritures) ; appels des connecteurs (`IConnectorService` : simulés, `ConnectorClient` : en direct) ; jetons (`TokenHandler`) |
| `Testing/` | lecture de `tests/` (`TestLoader`, données de test : `TestData`, réponses simulées : `ConnectorData`), exécution des suites et des cas, rapport JUnit (`JUnitReport`) |
| `Program.cs` | CLI |

**Typage.** Studio ne déclare aucun type : `AppTypes` les déduit de toutes les formules de l'app et des tests, par passes successives, avec `StudioEngine` : variables globales (`Set`), de contexte (`UpdateContext`, `Navigate`), collections (`Collect`), formules nommées, lignes des galeries et formulaires, fonctions des composants et de l'utilisateur. La validation des formules à l'écriture (fonctions de test hors des tests, `Reset` d'un contrôle non réinitialisable…) relève de Studio et de pp-toolkit, pas du runtime : une formule invalide donne une erreur à son exécution.

**Exécution.** Sur `RecalcEngine` sans recalcul (pas de `SetFormula` : il sert parce qu'il n'expose que les fonctions implémentées), avec les symboles d'`AppTypes`. Chaque contrôle, écran et l'App est un `RecordValue` dont les propriétés sont évaluées à chaque lecture : pas de graphe de dépendances ni de notification de changement, ce qui suffit sans rendu. Résolution d'une propriété : calculée (composant, timer, galerie, formulaire, carte, liste de choix), sinon valeur saisie, formule, entrée qui l'initialise, défaut du catalogue, vide ; valeur convertie vers le type de la propriété, comme Studio (`Text: =unNombre` → texte). Une formule est compilée une fois (par écran, élément, type attendu, enregistrements locaux et texte), avec ses enregistrements locaux : `ThisItem`, `TestCaseResult`, `TestSuiteResult`, paramètres d'une fonction de composant. Les formules nommées de `App.Formulas` sont recalculées avant chaque évaluation de premier niveau. Les fonctions canvas (`Navigate`, `Notify`…) sont déclarées par `CanvasLibrary` et exécutées par le runtime (`ICanvasHost`). Chaque cas de test part d'une app neuve : variables et collections vides, tables avec les données de test, aucune saisie, sélection, état de formulaire ni timer, horloge à 0.

**Réécritures** (`FormulaRewriter`), avant la liaison, pour ce que Studio accepte et pas le moteur : `Self` et `Parent` → nom du contrôle ; cible de `SetProperty(Ctrl.Prop, v)` → texte ; `Set(v, x)` → `__Set("v", x)` (record complété aux champs du type de la variable, union de ses `Set` comme dans Studio) ; `Filter(T, c1, c2)` → `Filter(T, (c1) && (c2))` ; `Choices(T.Col)` → `Choices(ShowColumns(T, Col))` ; `Patch`, `Collect`, `Update` et `UpdateIf` sur une table Dataverse → `__Track("T", …)` (fonction non stricte : reçoit l'erreur et la note pour `Errors`) ; comparaison de contrôles ou d'écrans (`App.ActiveScreen = Ecran1`) → comparaison de leurs noms. `__Set` et `__Track` n'existent qu'à l'exécution (`CanvasLibrary.AddRuntimeFunctions`).

**Pris en charge.**

- **Saisie** : `SetProperty`, puis `OnChange` (`OnCheck` / `OnUncheck` pour un booléen). La sortie d'un contrôle de saisie (`TextInput.Text`, `Toggle.Value`, `Checkbox.Checked`, `DatePicker.SelectedDate`…, classiques et modernes) vaut la valeur saisie, sinon son entrée (`Default`, `DefaultDate`). `Reset` efface la saisie. Dans une galerie, la saisie est propre à chaque ligne.
- **Listes de choix** (`DropDown`, `ComboBox`, `Radio`, `ListBox`, classiques et modernes, `TabList`) : `Selected` et `SelectedItems` d'après `Items` et l'entrée par défaut (`Default`, `DefaultSelectedItems`), première ligne pour une liste déroulante ; `SetProperty(dd.Selected, {…})`.
- **Galeries** : `ThisItem` (avec `IsSelected` si la formule s'en sert), `Selected` (ligne choisie, sinon `Default`, sinon la première), `AllItems`, `AllItemsCount`. `Select(galerie, ligne, contrôle?)` sélectionne la ligne et joue le `OnSelect` du contrôle dans cette ligne. Un contrôle lu hors de sa ligne vaut celui de la ligne sélectionnée. Galeries imbriquées : les `Items` de l'intérieure voient le `ThisItem` de l'extérieure, sélection et saisies de l'intérieure sont propres à chaque ligne extérieure.
- **Formulaires** : `ThisItem` des cartes (`Item`, vide en mode New), `Mode`, `DisplayMode`, `Updates` (`Update` de chaque carte, par `DataField`), `Unsaved`, `LastSubmit`, `Error`, `ErrorKind`. Validation : une carte est invalide si elle est `Required` et que son `Update` est vide (les contraintes de la colonne ne la rendent pas invalide : dans Studio, le champ de saisie tronque) ; `Valid` du formulaire si toutes ses cartes le sont. `SubmitForm` : formulaire invalide, rien n'est écrit, `Error` et `ErrorKind.Validation`, puis `OnFailure` ; sinon `Patch` en mode Edit, `Collect` en mode New, puis `OnSuccess` ou `OnFailure` (`ErrorKind.Sync`) ; le formulaire passe en Edit sur l'enregistrement soumis. Sans effet en mode View. `NewForm`, `EditForm`, `ViewForm`, `ResetForm`.
- **Composants locaux** : une formule de la définition s'évalue pour l'instance en cours, que le nom de la définition (`cmpX.Prop`) désigne. Entrée : formule de l'instance, sinon `Default` de la définition. Sortie, `OutputFunction` et `Action` : corps dans la définition ; `InputFunction` et `Event` : corps sur l'instance, sinon `Default`. Paramètres en portée, saisies des contrôles internes propres à chaque instance. `Reset(instance)` efface ces saisies et joue `OnReset`.
- **Timers**, sur une horloge virtuelle en ms : le temps n'avance qu'après chaque étape de test, jusqu'à la prochaine échéance des timers de l'écran courant (ceux des autres écrans sont en pause). Un timer démarre (`OnTimerStart`) quand son écran s'affiche avec `AutoStart` ou `Start` vrai, ou quand `Start` passe à vrai ; à l'échéance (démarrage plus `Duration`) : `OnTimerEnd`, puis redémarrage s'il est en `Repeat`. `Value` : temps écoulé, relevé à chaque avancée, gardé en fin de cycle et vu par `OnTimerStart` au redémarrage. `Start` à faux fige `Value`, le démarrage suivant reprend là où le timer s'était arrêté ; `Reset` l'arrête et remet `Value` à 0 (comportements relevés dans Power Apps).
- **`App.ActiveScreen`** : écran courant (`Name` : son nom).
- **Tables Dataverse** (`.msapr`) : typées (colonnes, choix, lookups, relations 1-N). Lignes lues dans leur source (`Data/ITableStore`, en mémoire avec les données de test) et gardées en cache, comme Power Apps entre deux `Refresh` ; une écriture est faite dans la source, puis dans le cache. Lookups et relations lus dans l'état courant de la table liée (un `Patch` de la ligne visée s'y voit). Une ligne est retrouvée par sa clé primaire (`Patch`, `Remove`, `SubmitForm`), sinon par ses champs de valeur simple ; clé générée à l'ajout, jamais modifiée ensuite. `Refresh` : lignes relues dans la source. `Set` et `UpdateContext` d'une table : copie détachée de la source. `Clear` et `ClearCollect` refusés (collections seulement, doc Microsoft). `Patch` d'un enregistrement sans clé (`Patch(T, Defaults(T), {…})`) : ajout de la ligne. Écriture d'un texte plus long que la longueur maximale de la colonne rejetée, comme par Dataverse (`ErrorKind.ConstraintViolated`). Composants de bibliothèque, contrôles hors catalogue, sources autres que Dataverse (Excel…) : noms connus, non typés.
- **Délégation**, comme dans Power Apps : sur une table Dataverse, `Filter`, `LookUp`, `Search`, `Sort`, `SortByColumns`, `FirstN`, `First`, `CountRows`, `CountIf`, et `Sum`, `Average`, `Min`, `Max` d'une colonne nombre, composés de l'intérieur vers l'extérieur (`FirstN(Sort(Filter(T, …), …), n)` : une seule requête, `$filter`, `$orderby` et `$top` en direct ; `Sum(Filter(T, …), Colonne)` : un agrégat, `$apply` en direct), sont exécutés par la source sur toutes ses lignes ; ce qui ne se traduit pas est évalué par le moteur sur les lignes en cache : les 500 premières (plafond de Power Apps par défaut). Rien ne se compose après un nombre de lignes fixé (`Filter(FirstN(T, 3), …)`, `Sum(FirstN(T, 3), …)` : sur ces 3 lignes). Conditions traduisibles : comparaison d'une colonne (texte, nombre, booléen, date, choix, guid, clé d'un lookup : `Projet.'Projet pp' = …`) à une valeur qui ne dépend pas de la ligne, `IsBlank`, `StartsWith`, `in` (texte contenu, liste de valeurs), `And`, `Or`, `Not` ; tri sur une colonne texte, nombre, booléen, date ou guid. Sémantique de Dataverse, relevée en direct et reproduite par les tables en mémoire : textes comparés et triés sans tenir compte de la casse ni des accents (`Nom = "elan"` trouve « Élan »), colonne vide différente de toute valeur (`<>`), ni inférieure ni supérieure, triée avant les valeurs (après en ordre décroissant). Comptages et agrégats : 50 000 lignes au plus, au-delà erreur `ErrorKind.Sync` (limite des agrégats de Dataverse, reproduite en mémoire) ; colonne vide ignorée, et sans aucune valeur, comme le moteur : vide, division par zéro pour `Average` (Dataverse renverrait 0, et tronque la moyenne d'une colonne entière : le runtime calcule la moyenne d'après la somme). Une ligne obtenue par délégation, hors du cache, s'écrit et se supprime par sa clé.
- **Connecteurs** (Office 365 Users, Outlook…, et connecteurs personnalisés), d'après leur description WADL, que Studio enregistre dans le `.msapr` : chaque opération est une fonction de l'espace de noms du connecteur (`'Utilisateursd’Office365'.UserProfileV2(id, {'$select': "mail"})`), comme dans Studio : paramètres obligatoires en arguments (champs du corps compris : `CreatePost("titre", 1)`), optionnels dans un dernier record (champ inconnu ou de mauvais type refusé au typage), connexion remplie par le runtime ; résultat typé d'après la réponse (record, table, tableau de valeurs en table à une colonne `Value`, objet non typé), `true` pour une opération sans réponse. Une opération qui écrit (méthode autre que GET) est réservée aux formules d'action. Appel refusé (réponse simulée `Error`, appel non simulé, erreur du service en direct) : erreur `ErrorKind.Network` avec son message. Réponse lue d'après le type de l'opération : champs absents vides, champs en trop ignorés ; image en data URI.
- **Fonctions** : `App.OnStart`, écran de départ, `Set`, `UpdateContext`, `Navigate` et `Back` (`OnVisible` / `OnHidden`, contexte), `Select`, `Reset`, `Notify`, `Trace`, `Assert`, `SetProperty`, `Collect`, `ClearCollect`, `Patch`, `Filter` à plusieurs conditions ; `Self`, `Parent`, formules nommées ; `IsMatch`, `Match`, `MatchAll`, `JSON`, `ParseJSON`, `Distinct` (fonctions du moteur). Et :
  - `GroupBy(T, c1…, g)` : une ligne par valeur distincte des colonnes `c1…`, dans l'ordre de première apparition, `g` : table des autres colonnes du groupe ; `Ungroup(T, g)` : une ligne par ligne de `g` (groupe vide : aucune ligne). Colonnes en identifiants, noms d'affichage compris, type du résultat d'après la table. Une colonne de `g` déjà présente dans `T` est refusée au typage ;
  - `Calendar.*` et `Clock.*` : dans la langue de l'évaluation, celle de `Text` et `Language` : en-US (défaut du moteur, quel que soit le système). `Clock.AmPm` et `Clock.AmPmShort` sont vides avec une horloge sur 24 heures ;
  - `HashTags` : `#` suivi de lettres, chiffres, `_` ou symboles monétaires, dont au moins une lettre ou un chiffre ;
  - `RecordInfo(ligne, info)` : toujours vrai sur une ligne Dataverse (aussi copiée dans une collection), faux sur un record vide, erreur hors Dataverse ;
  - `Remove(T, ligne…)`, `Remove(T, table)`, avec `RemoveFlags.All` (toutes les copies d'une ligne d'une collection) ; `RemoveIf(T, conditions…)` ; `UpdateIf(T, condition, changements, …)` (changements de la première condition vraie, évalués dans la ligne) ; `Update(T, ancienne, nouvelle, RemoveFlags.All?)` (ligne remplacée en entier, colonnes absentes vides). Conditions et changements évalués sur toutes les lignes avant la première écriture ; renvoient la table modifiée. Un record écrit avec les noms d'affichage d'une table Dataverse est ramené à ses noms logiques ;
  - `User()` et `Param(nom)` : d'après `tests/_runtime.yaml`, utilisateur fictif par défaut ;
  - `Launch` : noté dans le rapport du cas (`Launches`) ;
  - `SaveData`, `LoadData` (lignes ajoutées à la collection ; erreur si rien n'est enregistré sous ce nom, sauf 3e argument vrai), `ClearData` : stockage en mémoire, vidé à chaque cas ;
  - `Errors(T, record?)` : erreurs de la dernière écriture en échec sur une table Dataverse (`Patch`, `Collect`, `Update`, `UpdateIf`, `SubmitForm` ; non vérifié dans Power Apps pour `Update` et `UpdateIf`) : `Record`, `Column` (colonne rejetée), `Message`, `Error` ; vide après une écriture réussie, et toujours sur une collection. Le `Remove` d'une ligne introuvable n'y figure pas (son erreur revient à l'appelant). `Revert` les efface ;
  - `Choices(T.Col)` : valeurs du choix ;
  - `Defaults(T)` : record de la forme de `T`, valeurs par défaut des colonnes d'après le `.msapr` (booléen, choix), vide sinon ;
  - `DataSourceInfo(T, info, Col)` (colonne en identifiant) : `DisplayName`, `Required`, `MaxLength`, `MinValue`, `MaxValue` d'après le `.msapr` ; permissions toujours vraies. `Required` : colonne exigée de l'app (`ApplicationRequired`), pas celles que Dataverse remplit (`SystemRequired` : clé, propriétaire, état) ;
  - `Validate(T, Col, valeur)` et `Validate(T, ligne, changements)` : vide si la valeur est valide, sinon le message (propre au runtime) de la première contrainte enfreinte (`Required`, `MaxLength`, `MinValue`, `MaxValue`) ; dans la 2e forme, chaque colonne de la ligne modifiée (changements, sinon valeur de la ligne, sinon vide). Forme choisie au typage : 2e argument nom d'une colonne de `T` (identifiant, nom d'affichage compris), sinon record. Toujours vide sur une collection ;
  - `Relate` / `Unrelate` : sur une relation 1-N d'une ligne (`ligne.'Tâches pp'` ; lookup visé : `ReferencingAttribute` de la relation dans le `.msapr`), le lookup de la ligne visée dans la table liée est mis à cette ligne, ou vidé (`Unrelate`, seulement s'il vise aujourd'hui la ligne de la relation). Ligne introuvable ou hors de la relation : erreur `NotFound`, rien n'est changé.

  Sans effet : `Copy`, `Download`, `Print`, `Exit`, `SetFocus`, `RequestHide`, `Enable` et `Disable` (signaux aux valeurs fixes). `Concurrent` : arguments évalués dans l'ordre. Les autres fonctions canvas donnent une erreur « non pris en charge ».
- **Test Studio** : `OnTestCaseStart`, `OnTestCaseComplete` (son erreur fait échouer le cas), `OnTestSuiteComplete` (son erreur est signalée sur la suite) ; un cas sans étape est ignoré, comme dans Studio.

**Limites.**

- Composants de bibliothèque.
- Connecteurs : opérations à corps binaire (envoi d'une photo…) absentes ; connecteurs tabulaires (listes SharePoint, SQL Server : sources de lignes, délégation) non pris en charge. En direct, la connexion utilisée est la première active de l'environnement pour l'API, parmi celles accessibles au compte (pas de référence de connexion, comme une canvas app pour un connecteur OAuth) : en CI, un utilisateur d'application n'a pas de connexion OAuth.
- Délégation : `CountRows` d'une table entière de plus de 50 000 lignes en erreur (Power Apps lit le nombre de lignes mis en cache par Dataverse, approché) ; agrégat d'un calcul (`Sum(T, Prix * Quantité)`), d'une date, `ShowColumns` / `AddColumns` sur une requête déléguée, tri sur un choix ou un lookup, `in` sur un choix multiple : évalués sur les 500 lignes en cache.
- Relations N:N non prises en charge : `ManyToManyRelationships` du `.msapr` ignorés (comme la clé `ManyToMany` des données de test), `Relate` / `Unrelate` ne visent que les relations 1-N (piste : table d'intersection, `database/docs/database.md`).
- Contraintes de Dataverse sur les tables en mémoire : seule la longueur maximale d'un texte est vérifiée à l'écriture (pas `Required`, `MinValue`, `MaxValue`), avec un `Message` propre au runtime. En direct, le serveur vérifie le reste, avec son message ; la longueur maximale est vérifiée avant l'envoi.
- Un `Patch` sur une ligne introuvable réussit sans rien écrire (Studio : erreur) : limite du moteur Power Fx 1.8.1.
- `Ungroup` d'une relation Dataverse refusé au typage : la table et la table liée ont des colonnes communes (colonnes système).
- Une formule qui dépend d'un élément non géré fait échouer le cas avec son erreur.

## Tests du moteur

`engine/tests/` (xUnit) : statut attendu de chaque cas Test Studio de six apps (`fixtures/apps`), lecture des éléments, des tables Dataverse, des connecteurs, des données de test et des réponses simulées, erreurs de chargement, formules refusées au typage, rapport JUnit. Délégation sur 600 lignes en mémoire (`DelegationTests` : filtre, recherche, tri, nombre de lignes, comptage et agrégats délégués sur toutes les lignes, le reste plafonné). Tables de `Donnees` en direct (`DataverseTests` : lecture, écritures relues par `Refresh` sur des lignes créées puis supprimées par le test, refus du serveur, mêmes requêtes déléguées à Dataverse et à la table en mémoire, qui doivent donner les mêmes lignes dans le même ordre et les mêmes agrégats) : seulement si `PP_CANVAS_ENV` donne l'URL d'un environnement qui contient ses tables (solution `pptst_`) et la ligne `DATA-001`, ignorés sinon. Connecteurs en direct (`ConnectorTests.Live*` : profil du compte, utilisateur inconnu, connecteur personnalisé, en lecture seule) : seulement si `PP_CANVAS_CONNECTORS_ENV` donne l'URL d'un environnement avec des connexions actives Office 365 Users et PP Runtime Test API (solution `PPRuntimeTests`).

| App | Contenu |
|---|---|
| `Runtime` | écrite pour le moteur (reprise de pp-toolkit) : saisie, collections et leurs modifications, navigation, contexte, formules nommées, galeries (imbriquées), formulaires (validation), listes de choix, composants locaux, timers, fonctions canvas, `_runtime.yaml` |
| `Donnees` | reprise de pp-toolkit : tables Dataverse avec données de test (YAML et CSV), lookups et relations, écritures relues par `Refresh`, `Errors`, `Defaults`, `DataSourceInfo`, `Validate` |
| `TestStudio` | copie de pp-toolkit (`pptst_pptestsstudio`) : plusieurs suites, `_app.yaml` |
| `Dataverse` | copie de pp-toolkit (`pptst_testcomposants`) : tables Dataverse et choix, composant de bibliothèque |
| `Connecteurs` | export de `pptst_pptestsstudio` réduit à un écran : connecteur Office 365 Users, réponses simulées |
| `ConnecteurPerso` | export de `pprt_ppruntimeconnecteurperso` : connecteur personnalisé (jsonplaceholder), réponses simulées |

## Ce que fournit Power Fx open source

- **`Engine` / `RecalcEngine`** (`Microsoft.PowerFx.Interpreter`) : parseur, typage, évaluation ; `RecalcEngine` recalcule en plus les formules quand leurs dépendances changent (`SetFormula(name, expr, onUpdate)`, `UpdateVariable`).
- **Fonctions de données** : `Set`, `Collect`, `ClearCollect`, `Patch`, `Clear` sont implémentées par le moteur (son `Remove` refuse une table et `RemoveFlags.All` : le runtime le remplace). Regex (`EnableRegExFunctions`) et JSON (paquet `Microsoft.PowerFx.Json`) sont à activer dans la config.
- **Valeurs** (`RecordValue`, `TableValue`…) : de simples conteneurs, sans réseau ; une table Dataverse peut être un `TableValue` en mémoire.

Ce qu'il ne fournit pas : les fonctions canvas, qui sont des effets sur l'environnement (`Navigate`, `Notify`, `Reset`, `SubmitForm`…), et le rendu des contrôles. `Microsoft.PowerFx.Connectors` est un client OData / HTTP vers de vrais services, sans mode local, et n'est pas nécessaire : une source locale se branche par `TableValue`.

Le code du moteur vient du runtime de tests de pp-toolkit (jusqu'au commit `8534f58`, novembre 2026) ; les deux projets évoluent séparément.

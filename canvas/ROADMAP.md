# Roadmap du runtime canvas

Ce que l'on **va** faire. Ce qui existe déjà : [README](README.md) (présentation) et [docs](docs/) (la technique, au présent) ; la liste complète des limites de parité : [docs/support.md](docs/support.md). Une capacité se démontre sur une fixture, et ses comportements sont relevés et reproduits, avant de la tenir pour faite — un reste ne quitte son plan que par décision explicite.

## Cible

Le runtime complet : le moteur, réactif, qui pousse l'état vers un front ; processus local en dev, dans le navigateur en prod ([plus tard](#plus-tard)).

```
app : Src/*.pa.yaml + *.msapr (+ tests/*.yaml)
                    ↓
    ┌───────────────────────────────┐
    │     Runtime (C#)              │
    │  éléments de l'app            │
    │  + RecalcEngine (évaluation)  │  ← avec la config d'AppTypes
    │  + cellules et dépendances    │
    │  + fonctions canvas           │
    │  + sources locales (TableValue)│
    │  + boucle d'événements        │
    └───────────────┬───────────────┘
                    ↓
     lot de fin d'action → WebSocket → front (Fluent)
     clic → WebSocket → Select(Button1)
```

Le front ne fait que projeter l'état du moteur : rien d'évalué, pas de catalogue, rien d'anticipé ([frontend](docs/frontend.md)). Contrôles modernes : mapping quasi 1:1 vers Fluent v9 ; classiques : CSS brut, comportement d'après [WinJS](https://github.com/winjs/winjs) (MIT, archivé), look relevé contre le player. Hors périmètre : composants PCF.

## Frontend à rendre

Le moteur tient déjà l'état et le publie ; `pp-canvas dev` sert le front construit à la même origine que son WebSocket (une commande, une URL pour lancer une app) ; le front rend la sous-fenêtre, les contrôles modernes (27) et six classiques (`Label`, `Classic/Button`, `Classic/TextInput`, `Classic/Icon`, `Rectangle`, `Image`). Dans l'ordre :

- **Layouts composés** : GroupContainer (auto-layout horizontal/vertical/stack/grid, `autoLayoutInputs`/`gridLayoutInputs` du catalogue), Gallery (hauteur variable), Form/DataCard (colonnes, FluidGrid), DataTable et sa grille moderne (`ModernDataGrid`, `ModernDataGridColumn`). Le rendu d'une galerie emporte l'interaction qui l'accompagne : sélection de ligne, `viewport` au défilement, remise en haut au rechargement ([protocole](docs/protocol.md)) — et ses arrêts de tabulation, relevés : la galerie défilante est un arrêt (`role="list"`, `aria-label` de l'`AccessibleLabel`), ses lignes portent `role="listitem"`, `aria-posinset`, `aria-setsize`, une par une atteignables ([support](docs/support.md#focus-et-noms-accessibles)). Les listes de choix classiques apportent leur nom composé (« étiquette. valeur »). Relevés dans Studio au fur et à mesure.
- **Classiques restants** : rendre chaque contrôle, relever son look contre le player, CSS au plus près des mesures ; table complète des 180 icônes (27 ont un équivalent Fluent, les autres s'affichent par leur nom).

Contrôles classiques à rendre (`family: Classic` de `reference/controls.json`, liste indicative à ajuster selon les apps visées) : Classic/DropDown, Classic/CheckBox, Classic/Radio, Classic/Toggle, Classic/Slider, Classic/DatePicker, Classic/ComboBox, Circle, Arrow, HtmlViewer, Timer, Rating, Gallery, Form/FormViewer (+ DataCard/TypedDataCard, FluidGrid), DataTable (+ DataTableColumn), DataGrid, ListBox, Lookup, GroupContainer, Attachments, AddMedia.

Remisés, **non exclus** : la liste ci-dessus est un tri par usage (les apps visées d'abord), pas un verdict. Chacun reprend sa place dès qu'une app à faire tourner en a besoin, avec les mêmes règles de relevé et de fixture. Camera, scan de code-barres, micro, audio, vidéo, PowerBI, PDFViewer, FormsPro, export et import, charts (BarChart, LineChart, PieChart, Legend), formes (Triangle, Pentagon, Hexagon, Octagon, Star, PartialCircle), PenInput, RichTextEditor, SpeechControl, SalesNavigatorAccount, SalesNavigatorLead, EntityForm ; et les modernes de même nature, hors données (ModernAttachments, Geolocation, DataWedgeScanner, IoTDeviceManager, NativePdfViewer, NativePenInput, PowerVirtualAgentsChat, StreamVideo).

## Distribution

- Validation du binaire sur une machine sans .NET, lancé sans argument : le panneau d'exploration de la page ouvre une app par son chemin ([hosting](docs/engine/hosting.md#http-de-lhôte)). Autres cibles (`-r linux-x64`, `osx-arm64`) ; retenter le trimming de façon ciblée (commande de publication : [README](README.md)).
- **Mention de non-affiliation** : le [README](README.md) et les [docs](docs/README.md) nomment « Power Apps », « Dataverse » et « Power Platform » sans dire que le projet n'est ni affilié à Microsoft ni approuvé par lui. Une ligne à ajouter avant toute distribution ; le reste du cadre (marque, conditions d'utilisation de Studio, licence) est à trancher en lisant les conditions ([Et autour](#et-autour-prospectif)).

## À combler

Manques de parité avec Power Apps qu'aucun plan ne porte, ou qu'un plan écarte explicitement, à prendre entre deux :

- **Relations N-N** : deux restes assumés. Ce que Power Apps rend au **niveau formule** sur les cas limites n'a pas pu être relevé (aucun player publié sur cette relation) : `Relate` d'une association déjà présente, `Unrelate` d'une association absente — le runtime applique la sémantique de la source (doublon refusé, dissociation sans objet silencieuse, mesurée en direct contre DataWorld) ; à relever dès qu'un player le permet ([support](docs/support.md#tables)). Et le filtre sur une colonne N-N n'est **pas délégable** ici alors que Dataverse le délègue (`Microsoft.Dynamics.CRM.ContainValues`) : il retombe sur les 500 lignes en cache ([délégation](docs/engine/delegation.md)). Lever ce second reste demande `ContainValues` dans DataWorld (et `$expand` d'une navigation N-N) ; jusque-là, un test sur une telle condition peut réussir à tort au-delà de 500 lignes.
- **Thème** : les thèmes **prédéfinis du produit** (`RedTheme`…), que l'archive ne décrit que par leur nom, n'ont que la rampe statique de Fluent faute d'avoir été relevés ; les thèmes classiques (`References/Themes.json`, non lus) ; la règle de `PrimaryForeground` (blanc ou noir au meilleur contraste), ajustée sur six relevés dont un seul rend du noir, demande un second thème à `Primary` clair ([calcul](docs/fluent-theme-calcul.md)).
- **Export d'app hors solution** (écriture, côté pp-toolkit) : produire le dossier classique `manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`. La **lecture** est faite ici même : `.msapp` direct, dossier d'export et son `.zip` s'ouvrent sans `pac unpack`, en CLI, depuis le panneau d'exploration ou par dépôt ([hosting](docs/engine/hosting.md#http-de-lhôte)) ; fixtures `apps/Packaged/Runtime.msapp`, `apps/Exportee` et `apps/Exportee.zip`. Une app en archive n'a ni `tests/` ni `libraries/` : à fournir à côté.
- **Pagination SharePoint** : une liste de plus de 250 éléments (mesure abandonnée, la liste de test étant sur un autre environnement), et la mesure du défilement lui-même — qui demandent une galerie rendue (layouts composés).
- **Images** : résoudre les images dans un enregistrement (colonne image d'une table, `User().Image`) ; le contrôle `Image` se rend, restent ses mesures (`OriginalWidth`/`Height`, `Displayed*`, `Offset*`, `CalculateOriginalDimensions`, `EXIFOrientation`) et la `Sizing` des images modernes.
- **Propriétés en `Table` nu** (`Typing/Types.Property`) : le catalogue type **71 propriétés** « Table » sans colonnes (43 entrées, 28 sorties) (`Items`, `SelectedItems`, `DefaultSelectedItems`, `SeriesLabels`…), et ce n'est pas une lacune de l'extraction : leur schéma vient des données de l'app, pas du contrôle — `ModernCombobox.Items` vaut `ComboBoxSample` par défaut et une table Dataverse dans une vraie app, d'où `ItemDisplayText` à `ThisItem.Value1` ou `ThisItem.Nom`. Le MCP ne peut rien déclarer de plus, il n'y a pas de schéma à écrire. Le trou est dans le moteur : `Types.Property` n'a aucun cas pour `Table` nu, qui tombe dans `_ => Opaque` (`UntypedObject`) — la propriété est déclarée d'un type que la formule de l'app refuse, sa valeur ne se calcule pas et part en erreur publiée. Correctif **local**, catalogue inchangé : un type table permissif ou différé (le mécanisme `Deferred` de l'inférence existe déjà, [typing](docs/engine/typing.md)), en vérifiant qu'il ne masque pas d'erreur de typage légitime. À ne pas confondre avec `App.SizeBreakpoints`, dont le schéma est fixe et connu (`Value: Number`) et que le vocabulaire étendu `Table(Value: Number)` d'`app-screen.json` règle : ce précédent ne s'applique pas ici.
  Symptôme visible aujourd'hui sur les 4 listes modernes (`ModernCombobox`, `ModernRadio`, `ModernTabList`, `ModernDropdown`) : options vides à l'écran alors que les lignes, elles, sont publiées (`rows`) — le reste des listes (sélection, lignes, `pick`) marche. Les 67 autres portent sur des contrôles pas encore rendus (`DataTable.Items`, `DataGrid.Items`, `Classic/DropDown.Items`, `Classic/ComboBox.Items`, `Breadcrumb.Items`, `Copilot.Items`, charts, `Camera.AvailableDevices`, `Export.Data`…) et retomberont sur le même mur au fil de [Frontend à rendre](#frontend-à-rendre) : à traiter d'un coup, pas contrôle par contrôle.
- **`ItemDisplayText` des listes modernes** : son défaut (`ThisItem.Value1`) échoue pour une autre raison — ces contrôles portent `nesting.replicates: false` au catalogue, donc `ThisItem` n'est pas dans la portée, alors que Studio l'y met bien pour cette propriété. Demande une portée par ligne sans réplication des enfants ; à relever dans Studio avant de trancher.
- **`ModernDatePicker.StartOfWeek`** : l'enum est déjà connue du moteur Power Fx et n'entre donc pas dans la table d'enums de l'app ; la propriété part en erreur publiée. Cause distincte des deux précédentes.
- **Tailles d'écran** : le `DocumentAppType` web (non créable par le portail, défauts non relevés), le comportement sous `MinScreenWidth` (non testé), la table de seuils sur le fil, et le `ShowStatusBar` de l'application mobile native (aucun effet mesurable au player).
- **Écritures à vérifier en direct** (`--env`, tests `Live`) : `Patch` / `Remove` d'une ligne introuvable sur un connecteur tabulaire (pas d'upsert : l'erreur du service est rendue), et le `DELETE …/$ref` d'un lookup vidé sur une ligne recréée.

## Plus tard

**Runtime de prod en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur), l'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le runtime de dev et celui de prod partagent le même moteur ; seul l'hôte change (transport, authentification). D'où, dès maintenant : un moteur sans hypothèse d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par interfaces. À vérifier le moment venu : Power Fx 1.8.1 sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

Repli si les mesures sont mauvaises : compiler l'IR en JS, comme Power Apps. Le typage reste en C# ; le coût est une seconde implémentation de la sémantique des valeurs (blank, erreurs, coercions) et de la bibliothèque, vérifiée par les mêmes suites de tests.

**Fork de Power Fx, internes rendus publics** : le moteur compile contre **26 types `internal`** de Power Fx, ouverts au build par Krafs.Publicizer — mesure : retirer les `<Publicize>` du `.csproj` donne 264 erreurs de compilation. Quatre familles ([dépendances](docs/dependencies.md#power-fx-et-ses-internes)) : IR et délégation (`IntermediateNode`, `IRTransform`, `RewritingIRVisitor`, `CallNode`, `BinaryOpNode`, `ScopeSymbol`…), typage et valeurs (`DType`, `DKind`, `TexlBinding`, `BuiltinFunction`, `InMemoryTableValue`…), résolution de noms (`INameResolver`, `NameLookupInfo`, `ComposedReadOnlySymbolTable`), intégration hôte (`IExternalControl`, `IExternalEntity`, `IExternalRule`, `IExternalOptionSet`, `IExternalControlTemplate`) ; plus `RecordValue.TryGetField` et `TryGetFieldAsync`, `protected` en surface publique et substitués avec une accessibilité élargie par `ControlRecord`, `LinkedRecord` et `RecordView`. C'est donc l'épine typage + évaluation, pas une périphérie qu'un adaptateur isolerait — d'où le fork plutôt qu'un shim.

Forker `microsoft/Power-Fx`, passer ces membres en `public` et publier un paquet propre remplace une réécriture de métadonnées au build par un diff explicite, ancré sur un commit connu. Le risque de casse n'est pas le moteur : la rétrocompatibilité de Power Fx est excellente, et c'est bien ce qui fera encore tourner des apps dans dix ans. Il s'agit de **posséder** le couplage au lieu de le subir, et de rendre visible ce qui est aujourd'hui magique. À vérifier au passage : le trimming, désactivé notamment à cause de Publicizer ([README](README.md)), devrait mieux se comporter sur une métadonnée réellement publique.

Variante moins coûteuse, à tenter avant : upstreamer la famille `IExternal*` et le hook `IRTransform`. Ce sont les points d'extension que Power Fx prévoit pour ses hôtes ; leur accessibilité `internal` ressemble à un oubli en amont. Ce qui ne remonterait pas resterait dans le fork.

**Front v2 — htmx + Fluent WC + _hyperscript**, si le low-tech a du sens une fois la valeur prouvée : second consommateur du même protocole, une page HTML avec des `<fluent-*>` (Web Components Fluent, agnostiques du framework, même rendu que v1) et un écouteur WebSocket.

1. **htmx comme transport, pas comme renderer.** L'[extension WebSocket](https://htmx.org/extensions/ws/) d'htmx 2 (`hx-ext="ws"`, `ws-connect="/ws"`) déclenche `htmx:wsBeforeMessage` avec le message dans `event.detail.message` ; on l'annule : aucun swap.
2. **_hyperscript applique l'état** : `on … set …` écrit une valeur dans un attribut, une propriété ou `@text`, sans composant ni build.
3. **Remontée** : `ws-send` envoie les valeurs du formulaire ; `htmx:wsConfigSend` en remplace le corps (`event.detail.messageBody`) par `{seq, select: …}`.

```html
<body hx-ext="ws" ws-connect="/ws"
      _="on htmx:wsBeforeMessage(event)
           halt the event
           set m to JSON.parse(event.detail.message)
           for key in Object.keys(m.props or {})
             …appliquer m.props[key] à l'élément et à la propriété de la clé
           end
         end">
  <fluent-label id="Label1">…</fluent-label>
  <fluent-button id="Button1" ws-send>…</fluent-button>
</body>
```

L'`id` est la cible du contrôle (`Label1`, dans une galerie `lblNom#@3`, à échapper par `CSS.escape`), comme en v1. Risque : _hyperscript est peu répandu et se lit mal au-delà de quelques lignes. À vérifier avant de la promettre : les Web Components Fluent couvrent-ils tous les contrôles modernes que couvre React v9 ?

Fonctions canvas sans équivalent local, à trancher (certaines avec le front) : `Confirm` (boîte de dialogue), `PDF` (expérimentale, rendu d'un écran ou d'un conteneur), `ReadNFC` (capteur), `ShowHostInfo`, fonctions `AI*` (modèles d'IA de Power Platform), `Dataverse.Unmask` (colonnes masquées).

## Pièges

- **Délégation** : une source simulée doit sélectionner les mêmes lignes que la vraie, sinon un test peut réussir à tort. La sémantique de chaque source (casse, accents, colonnes vides, tri) se relève en direct (`DataverseTests`, `SharePointTests`, `TabularTests`, `DataverseN2NTests`) et s'étend avec chaque nouvelle fonction déléguée. Écart connu : les conditions sur une colonne N-N, que Dataverse délègue et pas nous ([À combler](#à-combler)).
- **Réponses simulées** : vérifiées d'après les types de la WADL, pas d'après le comportement du service (champs remplis, erreurs) : un test en direct (`--env`) reste la référence.
- **Rendu des contrôles classiques** : sans Fluent, réimplémentés d'après WinJS ; la fidélité visuelle (styles, tailles, comportements du player) se vérifie contrôle par contrôle contre Studio. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

## Docs utiles

- Repo Power-Fx, `docs/overview.md` : le comportement du runtime (« *recalculates automatically* », « *always live* »), pas seulement le langage.
- Repo Power-Fx, `docs/imperative.md` : `Set`, `Collect` et `Patch` comme langage impératif sur des données en mémoire.
- pp-toolkit, `docs/tests.md` : les limites actuelles des tests côté Microsoft (pas d'exécution locale, Test Engine déprécié depuis avril 2026), que ce runtime lève.

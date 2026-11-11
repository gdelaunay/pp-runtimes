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

- **Layouts composés** : GroupContainer (auto-layout horizontal/vertical/stack/grid, `autoLayoutInputs`/`gridLayoutInputs` du catalogue), Gallery (hauteur variable), Form/DataCard (colonnes, FluidGrid), DataTable et sa grille moderne (`ModernDataGrid`, `ModernDataGridColumn`). Le rendu d'une galerie emporte l'interaction qui l'accompagne : sélection de ligne, `viewport` au défilement, remise en haut au rechargement ([protocole](docs/protocol.md)), et ses arrêts de tabulation ([support](docs/support.md#focus-et-noms-accessibles)) : galerie défilante `role="list"` et `aria-label`, lignes `role="listitem"`/`aria-posinset`/`aria-setsize`, arrêts ligne par ligne — comme le nom composé des listes de choix classiques (« étiquette. valeur ») avec leur contrôle. Relevés dans Studio au fur et à mesure.
- **Classiques restants** : rendre chaque contrôle, relever son look contre le player, CSS au plus près des mesures ; table complète des 180 icônes ([support](docs/support.md#contrôles-rendus)).

Contrôles classiques à rendre (`family: Classic` de `reference/controls.json`, liste indicative à ajuster selon les apps visées) : Classic/DropDown, Classic/CheckBox, Classic/Radio, Classic/Toggle, Classic/Slider, Classic/DatePicker, Classic/ComboBox, Circle, Arrow, HtmlViewer, Timer, Rating, Gallery, Form/FormViewer (+ DataCard/TypedDataCard, FluidGrid), DataTable (+ DataTableColumn), DataGrid, ListBox, Lookup, GroupContainer, Attachments, AddMedia.

Remisés, **non exclus** : la liste ci-dessus est un tri par usage (les apps visées d'abord), pas un verdict. Chacun reprend sa place dès qu'une app à faire tourner en a besoin, avec les mêmes règles de relevé et de fixture. Camera, scan de code-barres, micro, audio, vidéo, PowerBI, PDFViewer, FormsPro, export et import, charts (BarChart, LineChart, PieChart, Legend), formes (Triangle, Pentagon, Hexagon, Octagon, Star, PartialCircle), PenInput, RichTextEditor, SpeechControl, SalesNavigatorAccount, SalesNavigatorLead, EntityForm ; et les modernes de même nature, hors données (ModernAttachments, Geolocation, DataWedgeScanner, IoTDeviceManager, NativePdfViewer, NativePenInput, PowerVirtualAgentsChat, StreamVideo).

## Distribution

- Validation du binaire sur une machine sans .NET, lancé sans argument : le panneau d'exploration de la page ouvre une app par son chemin ([hosting](docs/engine/hosting.md#http-de-lhôte)). Autres cibles (`-r linux-x64`, `osx-arm64`) ; retenter le trimming de façon ciblée (commande de publication : [README](README.md)).
- **Intégration continue au moment de la release**, pas avant : les suites existent (`dotnet test engine`, `npm test`, `npm run typecheck`, et `npm run test:live` contre un runtime de dev local — aucun secret pour ces quatre-là), rien ne les déclenche. Le seul étage qui en demande est le mode direct (`--env`, tests `Live` du moteur sur des environnements réels) — à poser alors, sur les runners du Forgejo qui héberge le dépôt.
- **Mention de non-affiliation** : le [README](README.md) et les [docs](docs/README.md) nomment « Power Apps », « Dataverse » et « Power Platform » sans dire que le projet n'est ni affilié à Microsoft ni approuvé par lui. Une ligne à ajouter avant toute distribution ; le reste du cadre (marque, conditions d'utilisation de Studio, licence) est à trancher en lisant les conditions ([Et autour](#et-autour-prospectif)).

## À combler

Manques de parité avec Power Apps qu'aucun plan ne porte, ou qu'un plan écarte explicitement, à prendre entre deux :

- **Relations N-N** : deux restes assumés ([support](docs/support.md#tables)). Les cas limites au **niveau formule** (`Relate` d'une association déjà présente, `Unrelate` d'une association absente) ne sont pas relevés au player : à relever dès qu'un player publié le permet. Et le filtre sur une colonne N-N n'est **pas délégable** ici alors que Dataverse le délègue (`Microsoft.Dynamics.CRM.ContainValues`) : il retombe sur les 500 lignes en cache ([délégation](docs/engine/delegation.md)). Lever ce second reste demande `ContainValues` dans DataWorld (et `$expand` d'une navigation N-N) ; jusque-là, un test sur une telle condition peut réussir à tort au-delà de 500 lignes.
- **Thème** : les thèmes **prédéfinis du produit** (`RedTheme`…), que l'archive ne décrit que par leur nom, n'ont que la rampe statique de Fluent faute d'avoir été relevés ; les thèmes classiques (`References/Themes.json`) ne sont pas lus ; la règle de `PrimaryForeground` demande un second thème à `Primary` clair pour être confirmée ([calcul](docs/fluent-theme-calcul.md#6-ce-que-power-apps-y-ajoute), [support](docs/support.md#navigation-et-app)).
- **Export d'app hors solution** (écriture, côté pp-toolkit) : produire le dossier classique `manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`. La **lecture** est faite ici même : `.msapp` direct, dossier d'export et son `.zip` s'ouvrent sans `pac unpack`, en CLI, depuis le panneau d'exploration ou par dépôt ([hosting](docs/engine/hosting.md#http-de-lhôte)) ; fixtures `apps/Packaged/Runtime.msapp`, `apps/Exportee` et `apps/Exportee.zip`. Une app en archive n'a ni `tests/` ni `libraries/` : à fournir à côté.
- **Pagination SharePoint** : une liste de plus de 250 éléments (non mesurée : la liste de test est sur un autre environnement), et la mesure du défilement lui-même — qui demandent une galerie rendue (layouts composés).
- **Images** : résoudre les images dans un enregistrement (colonne image d'une table, `User().Image`) ; le contrôle `Image` se rend, restent ses mesures (`OriginalWidth`/`Height`, `Displayed*`, `Offset*`, `CalculateOriginalDimensions`, `EXIFOrientation`) et la `Sizing` des images modernes.
- **Propriétés en `Table` nu** : 71 propriétés du catalogue sont typées « Table » sans colonnes, et le moteur n'a pas de cas pour ce type ([typing](docs/engine/typing.md#types)). Correctif **local**, catalogue inchangé — leur schéma vient des données de l'app, l'amont n'a rien à déclarer ([règle de correction](docs/dependencies.md#pp-toolkit)) : un type table permissif ou différé (le mécanisme `Deferred` de l'inférence existe déjà), en vérifiant qu'il ne masque pas d'erreur de typage légitime. À ne pas confondre avec `App.SizeBreakpoints`, dont le schéma est fixe et connu (`Value: Number`) et que le vocabulaire étendu `Table(Value: Number)` d'`app-screen.json` règle : ce précédent ne s'applique pas ici.
  Visible aujourd'hui sur les 4 listes modernes rendues (`ModernCombobox`, `ModernRadio`, `ModernTabList`, `ModernDropdown`) : options vides à l'écran alors que les lignes sont publiées ([support](docs/support.md#contrôles-rendus)) ; le reste des listes (sélection, lignes, `pick`) marche. Les 67 autres portent sur des contrôles pas encore rendus (`DataTable.Items`, `DataGrid.Items`, `Classic/DropDown.Items`, `Classic/ComboBox.Items`, `Breadcrumb.Items`, `Copilot.Items`, charts, `Camera.AvailableDevices`, `Export.Data`…) et retomberont sur le même mur au fil de [Frontend à rendre](#frontend-à-rendre) : à traiter d'un coup, pas contrôle par contrôle. Même élan pour la recherche d'une ligne dans les listes rendues (par `indexOf`, donc deux boucles imbriquées si la liste est longue) : passer à une map identité → index par rendu.
- **`ItemDisplayText` des listes modernes** : son défaut (`ThisItem.Value1`) échoue pour une autre raison — ces contrôles portent `nesting.replicates: false` au catalogue, donc `ThisItem` n'est pas dans la portée, alors que Studio l'y met bien pour cette propriété. Demande une portée par ligne sans réplication des enfants ; à relever dans Studio avant de trancher.
- **`ModernDatePicker.StartOfWeek`** : l'enum est déjà connue du moteur Power Fx et n'entre donc pas dans la table d'enums de l'app ; la propriété part en erreur publiée. Cause distincte des deux précédentes.
- **Tailles d'écran** : le `DocumentAppType` web (non créable par le portail, défauts non relevés), le comportement sous `MinScreenWidth` (non testé), la table de seuils sur le fil, et le `ShowStatusBar` de l'application mobile native (aucun effet mesurable au player).
- **Vider `npm run lint`** (11 constats à l'écriture de la config, quatre natures) : `field.ts` et `frame.tsx` écrivent des refs pendant le rendu et posent un état dans un effet là où la taille bornée de la sous-fenêtre se dériverait ; `errorbar.tsx` et `explorer.tsx` règlent par effet ce qui se dérive de la valeur montrée ; le `style` publié de `Breadcrumb` n'est pas posé (défaut de rendu, la boîte est perdue) ; `<Icon>` issu d'une table d'icônes passe pour une création de composant au rendu. Puis passer `lint` dans `build`, donc dans le build du moteur.
- **Relevés de rendu à faire** (le front code déjà, mais sur une hypothèse non mesurée ; à porter ensuite dans les limites de [support](docs/support.md#contrôles-rendus), dont la ligne « Non établi » couvre déjà les formats du champ date) : le rythme d'`OnChange` d'un `ModernSlider` pendant le glissé — aujourd'hui un envoi par étape, peut-être faut-il la release ; ce qu'affiche un `ModernCombobox` en `SelectMultiple` — aujourd'hui rien, la valeur de retour est posée à vide ; le rythme de saisie d'un `ModernDatePicker` (un seul format essayé, `jj/mm/aaaa`) — c'est lui qui dit si le champ date se câble sur la mécanique commune des saisies ([frontend/rendering](docs/frontend/rendering.md#vues)) ou reste à part.

- **Écritures à vérifier en direct** (`--env`, tests `Live`) : `Patch` / `Remove` d'une ligne introuvable sur un connecteur tabulaire (pas d'upsert : l'erreur du service est rendue), et le `DELETE …/$ref` d'un lookup vidé sur une ligne recréée.

## Plus tard

**Runtime de prod en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur), l'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le runtime de dev et celui de prod partagent le même moteur ; seul l'hôte change (transport, authentification). D'où, dès maintenant : un moteur sans hypothèse d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par interfaces. À vérifier le moment venu : Power Fx 1.8.1 sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`), resize continu d'une app réactive à nombreuses formules liées à `App.Width` (la file fusionne les tailles en attente ; le coût d'un recalcul reste à mesurer). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

Repli si les mesures sont mauvaises : compiler l'IR en JS, comme Power Apps. Le typage reste en C# ; le coût est une seconde implémentation de la sémantique des valeurs (blank, erreurs, coercions) et de la bibliothèque, vérifiée par les mêmes suites de tests.

**Contrat publié avant séparation** : ce qui rend l'engine consommable de l'extérieur — second front, outil tiers, port TS du moteur — n'est pas un dépôt de plus mais un contrat lisible par machine et une suite de conformité. À faire ici, un jour ou l'autre : `protocol.md` doublé d'un schéma versionné (messages, clés de cellule) et des fixtures de conformance sorties de `frontend/react/src/testdata.ts` pour un dossier `conformance/` à la racine, joué par les deux côtés — aujourd'hui le garde-fou [`live.test.tsx`](docs/frontend/testing.md) ne compare que front ↔ runtime de dev. Un port TS aurait de plus besoin des mêmes suites de formules pour confronter la sémantique des valeurs (blank, erreurs, coercions) : c'est le même objet, déjà visé par le repli « compiler l'IR en JS » ci-dessus.

Déclencheur d'une séparation en dépôts : un consommateur du `/ws` hors de ce dépôt, ou le premier commit sérieux d'un port. Tant que le front unique est consommé par la cible `BuildFrontend`, le monorepo évite la double écriture à chaque champ de message ajouté (les batchs des galeries et formulaires viennent) et garde `dotnet run … dev` en une commande. Variante intermédiaire si un tiers doit juste exécuter l'engine sans Node : publier le front en paquet (ou en ressource de release) que MSBuild sait prendre en repli — pas un sous-module.

**Fork de Power Fx, internes rendus publics** : le moteur compile contre les internes de Power Fx, ouverts au build par Krafs.Publicizer — surface mesurée dans [dépendances](docs/dependencies.md#power-fx-et-ses-internes). C'est l'épine typage + évaluation, pas une périphérie qu'un adaptateur isolerait — d'où le fork plutôt qu'un shim.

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

- **Délégation** : une source simulée doit sélectionner les mêmes lignes que la vraie, sinon un test peut réussir à tort — d'où les tests en direct qui comparent les deux, à étendre avec chaque nouvelle fonction déléguée ([testing](docs/engine/testing.md#tests-du-moteur)). Écart connu : les conditions sur une colonne N-N, que Dataverse délègue et pas nous ([À combler](#à-combler)).
- **Réponses simulées** : vérifiées d'après les types de la WADL, pas d'après le comportement du service (champs remplis, erreurs) : un test en direct (`--env`) reste la référence.
- **Rendu des contrôles classiques** : sans Fluent, réimplémentés d'après WinJS ; la fidélité visuelle (styles, tailles, comportements du player) se vérifie contrôle par contrôle contre Studio. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

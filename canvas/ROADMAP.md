# Roadmap du runtime canvas

État actuel : [README.md](README.md).

## Cible

Le runtime complet : le moteur actuel, réactif, qui pousse l'état vers un front ; processus local en dev, dans le navigateur en prod ([plus tard](#plus-tard)).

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

Chaque dépendance qui change déclenche `onUpdate`, et le serveur pousse au front, en un lot par action, les valeurs changées : « Excel qui recalcule une cellule ». Le chemin d'un clic est celui de `Select(...)` dans les tests. Les deux usages en découlent : une preview (runtime et front), et les tests (le même runtime, sans front, avec les étapes en entrée).

## Étapes, dans l'ordre

Une étape est **close** quand sa capacité marche, se démontre sur une fixture, et que les comportements qu'elle couvre sont relevés et reproduits. Les détails de parité font partie de l'étape qui les rend : un reste ne quitte son étape que par décision explicite, dite dans l'étape (fonction d'une autre tranche, mesure impossible ou abandonnée) — pas par défaut.

1. **Base locale** à la place de Dataverse : DataWorld, service à part compatible avec la Web API ([database](../database/docs/database.md)), visé par `--dataverse http://localhost:5555`, sans jeton en local. Fait, `pp data` compris.
2. **Réactivité** : dépendances suivies par le runtime (`SetFormula` de `RecalcEngine` ne connaît que des noms de premier niveau, sans ligne de galerie ni instance de composant, ni l'état des contrôles) ; quand une UI écoute, `onUpdate` pour chaque valeur changée de l'écran courant après une action. Fait ([runtime](docs/engine/runtime.md#réactivité)).
3. **Runtime de dev** : un processus local qui reste lancé (ASP.NET Core, `pp-canvas dev <app>`), un WebSocket dans les deux sens vers l'UI ([protocole](docs/protocol.md)). **Close**, en trois tranches :
   1. *Moteur* : publication par lot en fin d'action (écran, lignes des galeries, sélection, propriétés) ; seulement les cellules invalidées, et les propriétés qui se rendent ; fenêtre des galeries ; en `Verify`, publication incrémentale comparée à un parcours complet ; saisie séparée de `OnChange` ; clic dans une ligne par son identité. Fait ([runtime](docs/engine/runtime.md#réactivité)).
   2. *Hôte* : `pp-canvas dev <app>`, WebSocket, file d'événements sérielle (le moteur n'est pas thread-safe ; frappes fusionnées par clé), valeurs en JSON, timers sur l'horloge réelle, état `busy` pendant une action lente. Fait ([hosting](docs/engine/hosting.md)).
   3. *Relevés saisie et pagination* : `DelayOutput` (0,5 s après la dernière frappe, repris à chaque frappe) et le chargement de galerie par paquets de 100 sont relevés au player publié et faits. La recharge à une nouvelle valeur de `Items` (écriture, `Refresh` ou requête changée) ne touche qu'une galerie **non triée** (100 lignes, défilement en haut, la preview de Studio garde le chargement : divergence) ; une galerie **triée** garde ses lignes mais perd sa sélection. Le sort de la sélection d'une galerie quand son enregistrement disparaît dépend du nombre d'opérations d'écriture dans la même action (N1, N10) : deux ou plus → première ligne ; une seule → perdue pour une table ou une galerie triée, position pour une collection ; `ClearCollect` → position ([support](docs/support.md#galeries)). Fait. Deux restes écartés d'ici explicitement : `TriggerOutput` ne concerne que les contrôles modernes, rendus en 4.5 ; la pagination sur une liste SharePoint n'est pas mesurable sur le banc (liste sur un autre environnement, [À combler](#à-combler)).
4. **Frontend** ([frontend](docs/frontend.md), [rendu](docs/support.md#rendu)) : le moteur tient l'état, le front le projette (rien d'évalué, pas de catalogue, rien d'anticipé). Contrôles modernes : mapping quasi 1:1 vers Fluent v9, sur lequel Power Apps les a construits. Classiques : CSS brut, comportement d'après [WinJS](https://github.com/winjs/winjs) (MIT, archivé), look relevé contre le player. Hors périmètre : composants PCF. Chaque tranche se démontre sur des fixtures de `engine/tests/fixtures/apps` : `Runtime` (layout Fixe) porte la saisie, simple et différée (`txtDiffere`), les composants (locaux et de bibliothèque), les timers, les galeries et formulaires (pas encore rendus) ; `Reactive` porte le layout Réactif (`resize`, `App.Width/Height`). Dans l'ordre :
   1. *Squelette* : client WS, store, registre, position absolue, textes, couleurs, clic aller-retour ; Screen, Rectangle, Label, Classic/Button, Classic/TextInput, Classic/Icon. Fait.
   2. *Layout de l'app* : sous-fenêtre redimensionnable, échelle en Fixe, `resize` en Réactif (continu, comme le player), dimensions publiées par le moteur, tailles et orientation d'écran par les formules par défaut relevées des exports. Fait ; l'échelle est relevée dans le player (comportement dans [support.md#rendu](docs/support.md#rendu)). Écarté d'ici explicitement : `ShowStatusBar` n'a aucun effet mesurable dans le player, de bureau comme web en mode appareil (relevé) — son effet éventuel est propre à l'application mobile native ([À combler](#à-combler)).
   3. *Interaction* : saisie classique (`DelayOutput` vrai ou non, valeur locale, brouillon abandonné à la reconnexion), focus préservé, navigation, état `busy`, et clavier/accessible : `TabIndex`, `AccessibleLabel`, `Live` et `Role` sont publiés sans usage, tabulation et nom accessible à câbler ici. Fait sauf le clavier et l'accessible. Écarté d'ici explicitement : la sélection de ligne et le défilement demandent une galerie rendue (4.4), `TriggerOutput` un contrôle moderne (4.5). Les transitions d'écran sont ignorées (décision : ni le moteur ni le front ne les jouent).
   4. *Layouts composés* : GroupContainer (auto-layout horizontal/vertical/stack/grid), Gallery (hauteur variable), Form/DataCard (colonnes, FluidGrid), DataTable. Placement des enfants d'un conteneur : propriétés `autoLayoutInputs` et `gridLayoutInputs` du catalogue. Une galerie rendue emporte l'interaction qui l'accompagne : sélection de ligne, `viewport` au défilement, remise en haut au rechargement ([protocole](docs/protocol.md)). Le plus difficile : relevés dans Studio au fur et à mesure.
   5. *Contrôles modernes* : registre Fluent v9 ; `TriggerOutput` (règles de saisie, [protocole](docs/protocol.md)) et les curseurs relevés (`not-allowed` en `Disabled`, [support](docs/support.md#rendu)) ; thème de l'app ([À combler](#à-combler)).
   6. *Classiques restants* : rendre chaque contrôle de la liste ci-dessous, et relever son look contre le player, CSS au plus près des mesures ; table complète des 180 icônes.
   7. *Intégration* : le front servi par le runtime de dev (commande `preview`) ; puis, si la valeur est prouvée, la [v2 htmx](#plus-tard).

   Classiques, liste indicative (`family: Classic` de `reference/controls.json`, 60 au total), à ajuster selon les apps visées. Conteneurs, galeries et formulaires se rendent en 4.4, les autres en 4.6 ; fait en 4.1 : Label, Classic/Button, Classic/TextInput, Classic/Icon, Rectangle.

   - **À rendre** : Classic/DropDown, Classic/CheckBox, Classic/Radio, Classic/Toggle, Classic/Slider, Classic/DatePicker, Classic/ComboBox, Classic/Icon, Image, Circle, Arrow, HtmlViewer, Timer, Rating, Gallery, Form/FormViewer (+ DataCard/TypedDataCard, FluidGrid), DataTable (+ DataTableColumn), DataGrid, ListBox, Lookup, GroupContainer, Attachments, AddMedia.
   - **Écartés pour l'instant** : Camera, Barcode, BarcodeScanner, Microphone, Audio, Video, Classic/StreamVideo, PowerBI, PDFViewer, FormsPro, Export, Import, charts (BarChart, LineChart, PieChart, Legend), formes (Triangle, Pentagon, Hexagon, Octagon, Star, PartialCircle), PenInput, RichTextEditor, SpeechControl, SalesNavigatorAccount, SalesNavigatorLead, EntityForm.

5. **Distribution** : binaire autonome sans SDK. Fait pour le CLI (`dotnet publish engine/src -c Release` : single file, self-contained, compressé, symboles embarqués, ~52 Mo sur win-x64). Reste : le front servi par le binaire (étape 4.7) ; validation sur une machine sans .NET ; autres cibles (`-r linux-x64`, `osx-arm64`) ; taille : trimming désactivé (réflexion de Power Fx, YamlDotNet, Publicizer), à retenter de façon ciblée.

Tables Dataverse et connecteurs sont lus et appelés par le runtime lui-même, sans les paquets Power Fx prévus pour : `Microsoft.PowerFx.Dataverse` (dernière version 1.3.2, mai 2025) est construit contre Power Fx 1.3.1 et ne se charge pas avec 1.8.1 (`DataverseDelegationParameters` : `TypeLoadException`), dépend des internes du moteur et passe par le SDK, pas par la Web API ; `Microsoft.PowerFx.Connectors` part de la description OpenAPI d'un connecteur, alors que l'app ne porte que sa WADL (celle de Studio). Power Fx 1.8.1 fournit l'abstraction de délégation (`IDelegatableTableValue`, `DelegationParameters`), pas la réécriture des formules en requêtes : elle est écrite dans le runtime (`Runtime.Delegation`), et servira aussi aux autres sources.

## À combler

Manques de parité avec Power Apps qu'aucune étape ne porte, ou qu'une étape écarte explicitement, à prendre entre deux (liste complète des limites : [docs/support.md](docs/support.md)) :

- **Relations N:N** : `ManyToManyRelationships` du `.msapr`, `Relate` / `Unrelate`, `ManyToMany` des données de test. Débloqué : DataWorld sert les associations N-N.
- **Thème** : fait côté moteur — `App.Theme` et les thèmes modernes portent les valeurs de l'app (rampe de marque calculée depuis la clé, la torsion et le dynamisme de `References/ModernThemes.json`, [support](docs/support.md#navigation-et-app)). Les teintes retouchées à la main (`ColorOverrides`) sont lues et appliquées. Reste : les thèmes **prédéfinis du produit** (`RedTheme`…), que l'archive ne décrit que par leur nom — le moteur leur donne la rampe statique de Fluent, faute de les avoir relevés ; les thèmes classiques (`References/Themes.json`, non lu, sans effet relevé sur `App.Theme`) ; et, côté front, monter le thème de l'app dans son propre `FluentProvider` — le chrome garde sa rampe fixe, et rien ne la relie encore au thème de l'app (étape 4.5 : la rampe de 16 teintes suffirait, elle arriverait dans le message de démarrage).
- **Export d'app hors solution** : le moteur attend un dossier avec `Src/*.pa.yaml` sur disque et un `*.msapr` à côté (`AppLoader.Load`, `Msapr.Find`) ; l'export classique de Studio (téléchargement hors solution) donne `manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`, archive qui contient les mêmes entrées (`Properties.json`, `Controls/`, `Src/`, `References/`) sans le préfixe `msapp/` — le moteur matche les entrées par suffixe, donc seule la localisation diffère. Reste : accepter ce dossier tel quel (trouver le `.msapp`, y lire `Src/`), côté moteur (`pp-canvas dev <dossier>`, fixtures) et pp-toolkit.
- **Pagination sur SharePoint** : le runtime pagine toute galerie sur une table de l'app (100 lignes, puis 100 de plus quand la fenêtre approche de la fin) ; une nouvelle valeur de `Items` (écriture, `Refresh`, recherche) recharge une galerie **non triée** — 100 lignes, défilement en haut, sélection au-delà retombant sur la première ligne — alors qu'une galerie **triée** (`Sort`) garde ses lignes et son défilement mais perd sa sélection (relevés N1 et N10 au player publié sur Dataverse : la preview de Studio garde le chargement ; le player d'une galerie non triée retombe à 200 et non à 100, cause non établie). Reste : une liste SharePoint de plus de 250 éléments (mesure abandonnée, la liste de test étant sur un autre environnement), et la mesure du défilement lui-même, qui demande une galerie rendue (étape 4.4).
- **Images de l'app** : côté moteur et hôte de dev, fait — médias chargés du `.msapr` (`References/Resources.json`, dont `SampleImage`), servis sur `GET /media/<nom>`, valeur d'`Image` qui nomme un média publiée comme l'URL que l'hôte lui donne (`RunContext.MediaUrl`), URL et data URI telles quelles. Reste, côté moteur : résoudre les images dans un enregistrement (colonne image d'une table, `User().Image`) ; le rendu du contrôle `Image` est à l'étape 4.6. Format vérifié sur un export Studio avec images ajoutées.
- **Tailles d'écran** : fait, par les formules par défaut relevées des contrôles publiés des exports (`Screen.Width/Height` bornés par `App.MinScreenWidth/Height`, `Screen.Size` d'après `App.SizeBreakpoints`, `Screen.Orientation`), ces trois propriétés de l'App portant les valeurs que Studio pose selon `DocumentAppType` ; les valeurs téléphone (`[1200; 1800; 2400]`, minima 640) et tablette (`[600; 900; 1200]`, minima 320), le compte strict au seuil et l'orientation d'un écran carré sont confirmés au relevé, et les formules de l'écran ne sont écrites ni dans son `.pa.yaml` ni dans son volet de propriétés (le catalogue en est la seule source). `App.Size` n'existe pas dans Power Apps (relevé). Reste : le `ShowStatusBar` de l'application mobile native (aucun effet mesurable dans le player, relevé), le `DocumentAppType` web (non créable par le portail, défauts non relevés), le comportement sous `MinScreenWidth` (non testé), et la table de seuils sur le fil. Le layout lui-même est fait : `DocumentLayout*` de `msapp/Properties.json` lus (`Model/AppLayout`, correspondance Studio : pp-toolkit `reference/app-settings.md`), publiés dans le champ `app` du message de démarrage, `App.Width/Height` calculés (taille rapportée par l'hôte en Réactif, message `resize`), `DesignWidth/DesignHeight` à la conception.
- **Écritures à vérifier en direct** (`--env`, tests `Live`) : `Patch` / `Remove` d'une ligne introuvable sur un connecteur tabulaire (pas d'upsert : l'erreur du service est rendue), et le `DELETE …/$ref` d'un lookup vidé sur une ligne recréée. L'upsert Dataverse, lui, est relevé sur le réseau du player (un seul `PATCH <entité>(<clé>)` sans `If-Match`, le seul champ modifié dans le corps ; la ligne est créée avec le défaut de ses colonnes et l'utilisateur qui écrit en propriétaire) — reste à passer nos propres écritures en direct.

## Plus tard

**Runtime de prod en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur), l'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le runtime de dev et celui de prod partagent le même moteur ; seul l'hôte change (transport, authentification). D'où, dès maintenant : un moteur sans hypothèse d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par interfaces. À vérifier le moment venu : Power Fx 1.8.1 sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

Repli si les mesures sont mauvaises : compiler l'IR en JS, comme Power Apps. Le typage reste en C# ; le coût est une seconde implémentation de la sémantique des valeurs (blank, erreurs, coercions) et de la bibliothèque, vérifiée par les mêmes suites de tests.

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

L'`id` est la cible du contrôle (`Label1`, dans une galerie `lblNom#@3`, à échapper par `CSS.escape`), comme en v1. Risque : _hyperscript est peu répandu et se lit mal au-delà de quelques lignes.

À vérifier avant de la promettre : les Web Components Fluent couvrent-ils tous les contrôles modernes que couvre React v9 ?

Fonctions canvas sans équivalent local, à trancher (certaines avec le front) :

- `Confirm` : boîte de dialogue ;
- `PDF` (expérimentale) : rendu d'un écran ou d'un conteneur ;
- `ReadNFC` : capteur ;
- `ShowHostInfo` : informations de l'hôte ;
- fonctions `AI*` : modèles d'IA de Power Platform ;
- `Dataverse.Unmask` : colonnes masquées de Dataverse.

## Pièges

- **Délégation** : une source simulée doit sélectionner les mêmes lignes que la vraie, sinon un test peut réussir à tort. La sémantique de chaque source (casse, accents, colonnes vides, tri) est relevée en direct, par `DataverseTests`, `SharePointTests` et `TabularTests`, à étendre avec chaque nouvelle fonction déléguée.
- **Réponses simulées** : vérifiées d'après les types de la WADL, pas d'après le comportement du service (champs remplis, erreurs) : un test en direct (`--env`) reste la référence.
- **Rendu des contrôles classiques** : sans Fluent, réimplémentés d'après WinJS ; la fidélité visuelle (styles, tailles, comportements du player) est à vérifier contrôle par contrôle contre Studio. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

## Docs utiles

- Repo Power-Fx, `docs/overview.md` : le comportement du runtime (« *recalculates automatically* », « *always live* »), pas seulement le langage.
- Repo Power-Fx, `docs/imperative.md` : `Set`, `Collect` et `Patch` comme langage impératif sur des données en mémoire.
- pp-toolkit, `docs/tests.md` : les limites actuelles des tests côté Microsoft (pas d'exécution locale, Test Engine déprécié depuis avril 2026), que ce runtime lève.

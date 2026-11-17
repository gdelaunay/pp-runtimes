# Roadmap du runtime canvas

Ce que l'on **va** faire. Ce qui existe déjà : [README](README.md) (présentation) et [docs](docs/fr/) (la technique, au présent) ; la liste complète des limites de parité : [docs/support.md](docs/fr/support.md). Une capacité se démontre sur une fixture, et ses comportements sont relevés et reproduits, avant de la tenir pour faite — un reste ne quitte son plan que par décision explicite.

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

Le front ne fait que projeter l'état du moteur : rien d'évalué, pas de catalogue, rien d'anticipé ([frontend](docs/fr/frontend.md)). Contrôles modernes : mapping quasi 1:1 vers Fluent v9 ; classiques : CSS brut, comportement d'après [WinJS](https://github.com/winjs/winjs) (MIT, archivé), look relevé contre le player. Hors périmètre : composants PCF.

## Frontend à rendre

Le moteur tient l'état et le publie ; `pp-canvas dev` sert le front à la même origine que son WebSocket ; le front rend la sous-fenêtre, les contrôles modernes et les classiques du catalogue ([support](docs/fr/support.md#contrôles-rendus)), écarts restants au player dans leurs limites.

- **Série de remisés** : rendre une série de contrôles parmi les remisés ci-dessous.
- **Passe de vérification manuelle** du front, contrôle par contrôle contre le player.

Remisés, **non exclus** : cette liste est un tri par usage (les apps visées d'abord), pas un verdict. Chacun reprend sa place dès qu'une app à faire tourner en a besoin, avec les mêmes règles de relevé et de fixture. Camera, scan de code-barres, micro, audio, vidéo, PowerBI, PDFViewer, FormsPro, export et import, charts (BarChart, LineChart, PieChart, Legend), formes (Triangle, Pentagon, Hexagon, Octagon, Star, PartialCircle), PenInput, RichTextEditor, SpeechControl, SalesNavigatorAccount, SalesNavigatorLead, EntityForm ; et les modernes de même nature, hors données (ModernAttachments, Geolocation, DataWedgeScanner, IoTDeviceManager, NativePdfViewer, NativePenInput, PowerVirtualAgentsChat, StreamVideo).

## Distribution

- Validation du binaire sur une machine sans .NET, y compris lancé seul (`pp-canvas` sans argument : la page s'ouvre sans app et son panneau d'exploration en ouvre une, [hosting](docs/fr/engine/hosting.md#http-de-lhôte)). `linux-x64` joue `pp-canvas test` et sert `pp-canvas dev` (page, `/app`, WebSocket) sous Debian sans .NET (WSL) ; restent un poste Windows sans SDK et `osx-arm64` (publié depuis Windows, jamais lancé : non signé, Gatekeeper à prévoir).
- **Intégration continue à jouer sur les forges** : `.github/workflows/` et `.forgejo/workflows/` (tests, release sur étiquette `v*`, et chaque lundi les tests avec la dernière version de Power Fx, `scripts/powerfx-latest.sh`) n'ont jamais tourné sur une forge. Au premier passage : versions des actions, image du runner Forgejo (étiquette `docker`), publication croisée, et `powerfx.yml` lancé à la main avec une version imposée. Reste hors CI le mode direct (`--env`, tests `Live` sur des environnements réels), le seul à demander des secrets.
- **Cadre juridique** : licence du projet, contenus relevés sur Studio et le player (catalogue, icônes, fixtures), marques et conditions d'utilisation de Studio, à trancher en lisant les conditions ([Et autour](#et-autour-prospectif)). La non-affiliation et les notices tierces sont posées ([README racine](../README.md)).

## À combler

Manques de parité avec Power Apps qu'aucun plan ne porte, ou qu'un plan écarte explicitement, à prendre entre deux :

- **Textes du player en anglais** : une locale par session, fr-FR ou en-US ([hosting](docs/fr/engine/hosting.md#session)) ; messages de Power Apps lus par l'app et textes des contrôles dans cette locale ([support](docs/fr/support.md)). Restent :
  - les défauts des propriétés, en français quelle que soit la locale ;
  - des textes relevés sur des comportements non rendus : `Classic/ComboBox` (`aria-describedby` « Ouvrez la fenêtre contextuelle pour sélectionner des éléments. » / « Open popup to select items. », région live à l'ouverture « Nombre d’éléments : 15 » / « Number of items: 15 ») ; galerie (région live au chargement « Number of items in Gallery: 30 Showing items 1 to 3 », français non relevé) ; `ModernDataGrid` (`role="grid"` nommé « Recherche de table » / « Search table ») ; `Attachments` (glisser : « Déposez vos fichiers ici » / « Drop your files here » ; région live « essai.txt attaché » / « essai.txt attached »).
- **Tailles d'écran** : le `DocumentAppType` `Web` prend les défauts de la tablette (relevé, [rapport-tailles-ecran.md](../rapport-tailles-ecran.md)) ; le moteur lui donne encore ceux du téléphone, et `support.md` le dit non relevé.


## Plus tard

**Runtime de prod en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur), l'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le runtime de dev et celui de prod partagent le même moteur ; seul l'hôte change (transport, authentification). D'où, dès maintenant : un moteur sans hypothèse d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par interfaces. À vérifier le moment venu : Power Fx 1.8.1 sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/fr/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`), resize continu d'une app réactive à nombreuses formules liées à `App.Width` (la file fusionne les tailles en attente ; le coût d'un recalcul reste à mesurer). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

Repli si les mesures sont mauvaises : compiler l'IR en JS, comme Power Apps. Le typage reste en C# ; le coût est une seconde implémentation de la sémantique des valeurs (blank, erreurs, coercions) et de la bibliothèque, vérifiée par les mêmes suites de tests.

**Contrat publié avant séparation** : ce qui rend l'engine consommable de l'extérieur — second front, outil tiers, port TS du moteur — n'est pas un dépôt de plus mais un contrat lisible par machine et une suite de conformité. À faire ici, un jour ou l'autre : `protocol.md` doublé d'un schéma versionné (messages, clés de cellule) et des fixtures de conformance sorties de `frontend/react/src/testdata.ts` pour un dossier `conformance/` à la racine, joué par les deux côtés — aujourd'hui le garde-fou [`live.test.tsx`](docs/fr/frontend/testing.md) ne compare que front ↔ runtime de dev. Un port TS aurait de plus besoin des mêmes suites de formules pour confronter la sémantique des valeurs (blank, erreurs, coercions) : c'est le même objet, déjà visé par le repli « compiler l'IR en JS » ci-dessus.

Déclencheur d'une séparation en dépôts : un consommateur du `/ws` hors de ce dépôt, ou le premier commit sérieux d'un port. Tant que le front unique vit ici, le monorepo évite la double écriture à chaque champ de message ajouté (les batchs des galeries et formulaires viennent). Le moteur se build déjà sans Node et se publie sans front (`publish.mjs --no-front`) : un tiers peut l'exécuter tel quel.

**Fork de Power Fx, internes rendus publics** : le moteur compile contre les internes de Power Fx, ouverts au build par Krafs.Publicizer — surface mesurée dans [dépendances](docs/fr/dependencies.md#power-fx-et-ses-internes). C'est l'épine typage + évaluation, pas une périphérie qu'un adaptateur isolerait — d'où le fork plutôt qu'un shim.

Forker `microsoft/Power-Fx`, passer ces membres en `public` et publier un paquet propre remplace une réécriture de métadonnées au build par un diff explicite, ancré sur un commit connu. Le risque de casse n'est pas le moteur : la rétrocompatibilité de Power Fx est excellente, et c'est bien ce qui fera encore tourner des apps dans dix ans. Il s'agit de **posséder** le couplage au lieu de le subir, et de rendre visible ce qui est aujourd'hui magique. Au passage : Power Fx, gardé entier au trimming à cause de Publicizer ([dépendances](docs/fr/dependencies.md)), pourrait être élagué sur une métadonnée réellement publique.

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

Fonctions canvas sans équivalent local, à trancher (certaines avec le front) : `PDF` (expérimentale, rendu d'un écran ou d'un conteneur), `ReadNFC` (capteur), `ShowHostInfo`, fonctions `AI*` (modèles d'IA de Power Platform), `Dataverse.Unmask` (colonnes masquées).

## Pièges

- **Délégation** : une source simulée doit sélectionner les mêmes lignes que la vraie, sinon un test peut réussir à tort — d'où les tests en direct qui comparent les deux, à étendre avec chaque nouvelle fonction déléguée ([testing](docs/fr/engine/testing.md#tests-du-moteur)).
- **Réponses simulées** : vérifiées d'après les types de la WADL, pas d'après le comportement du service (champs remplis, erreurs) : un test en direct (`--env`) reste la référence.
- **Rendu des contrôles classiques** : sans Fluent, réimplémentés d'après WinJS ; la fidélité visuelle (styles, tailles, comportements du player) se vérifie contrôle par contrôle contre Studio. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

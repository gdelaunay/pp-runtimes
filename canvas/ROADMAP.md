# Roadmap du runtime canvas

Ce que l'on **va** faire, pour l'hôte et le front de ce dépôt. Ce qui existe déjà : [README](README.md) (présentation) et [docs](docs/fr/) (la technique, au présent) ; les limites de parité du moteur : [support de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md), celles du rendu : [docs/support.md](docs/fr/support.md). Une capacité se démontre sur une fixture, et ses comportements sont relevés et reproduits, avant de la tenir pour faite — un reste ne quitte son plan que par décision explicite.

## Cible

Le runtime complet : le moteur (la lib [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas)), réactif, qui pousse l'état vers un front ; un hôte par usage, et un nom par hôte — le [studio](#sortie-de-ce-dépôt) qui sert et pilote, le [player](#sortie-de-ce-dépôt) qui projette, le full-player dans le navigateur ([plus tard](#plus-tard)), le player-mobile ([à concevoir](#sortie-de-ce-dépôt)). Le moteur ne change pas d'un hôte à l'autre.

```
app : Src/*.pa.yaml + *.msapr (+ tests/*.yaml)
                    ↓
    ┌───────────────────────────────┐
    │   Runtime (lib Pp.Canvas)     │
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

## Sortie de ce dépôt

Le moteur est sorti et publié ; il reste à faire sortir le reste. Ce dépôt est voué à se vider, puis à disparaître — `v0.2.0` est sa baseline (trois binaires, CI sur les deux forges). Les mouvements sont décidés ; leur ordre ne l'est pas.

**Le front part, la fenêtre seulement.** Il devient `pp-canvas-player` : un client mince, branché sur une app qui tourne déjà — il n'en ouvre aucune, n'en charge aucune, ne choisit rien. Le front extrait ne tient que la fenêtre de l'app : l'écran courant, les vues des contrôles, et tout le câblage du fil (`protocol.ts`, `keys.ts`, `store.ts`, `client.ts`, `runtime.tsx`, `render.tsx`, `views/`). Le cadre reste avec l'hôte, donc dans le studio : la sous-fenêtre (`frame.tsx`, `scale.ts` — poignées, zoom, `App.Width`/`App.Height`), le choix de l'app (`api.ts`, `host.tsx`), l'explorateur et le panneau des écrans (`explorer.tsx`, `screens.tsx`), le bandeau, la barre d'erreur, le thème du chrome ([frontend](docs/fr/frontend.md#modules)). Le cadre rend sa taille au moteur par `resize` : le studio devient consommateur du client du front extrait, rien de plus que le fil ne passe. Conséquences : le [contrat du fil](#contrat-du-fil) devient une dépendance de la séparation, plus une intention ; `live.test.tsx` compare deux dépôts au lieu de deux modules ; et ajouter un champ de message se paiera dans les deux. Que l'hôte se build sans Node et se publie sans front (`publish.mjs --no-front`) dit que la voie est libre.

**Dataworld part, en `pp-dataworld`.** La brique quitte ce dépôt comme le moteur l'a quitté : dépôt et lib propres, paquets sur le feed Forgejo, version épinglée chez les consommateurs, contenus livrés en fichiers libres — le geste est connu, il a été joué pour `Pp.Canvas`. Le runtime canvas la consommera par HTTP comme il consomme un environnement Dataverse ([README](../README.md) : les briques sont indépendantes) ; `database/docs/` part avec elle.

**Le runtime de dev devient le studio.** Nom à vérifier (`pp-canvas-studio`). Le studio est un cadre, des outils, et la lib en backend — rien de plus. Tout son code est celui de l'hôte d'aujourd'hui, réutilisé, déplacé, pas réécrit : CLI, données réseau, service de la page, choix de l'app, panneau des écrans, Test Studio, session. Ce qu'il faut écrire, c'est l'édition — le front actuel ne fait que projeter l'état ([frontend](docs/fr/frontend.md)). En face, `pp-toolkit` reste la caisse à outils du développeur (solution, `pac`, validateurs, corpus) : le studio en est l'extension, pas le successeur — les deux ouvrent le même dossier `apps/<App>` et tapent dans le même catalogue, celui du paquet.

**Le player-mobile reste à concevoir.** Ce qui est tenu : le moteur est le même, seul l'hôte change ; la famille `Mobile` du catalogue est déjà rendue (`views/mobile.tsx`), et [écarts assumés](docs/fr/support.md#écarts-assumés) liste ce que le navigateur offre et qu'un portage doit reprendre (`BarcodeReader`, `Geolocation`, `NativePenInput`, `NativePdfViewer`, `Export`). Ce qui manque : la forme — coque native autour du binaire, WebView sur le full-player, ou .NET mobile consommant la lib —, donc le rôle du player et qui tient les connecteurs. Rien n'est écrit tant qu'une cible n'est pas choisie.

## Contrat du fil

Ce qui rend le moteur consommable de l'extérieur n'est pas un dépôt de plus mais un contrat lisible par machine et une suite de conformité — le pas est fait pour le moteur (paquet, ports, suites de tests) ; il reste à faire pour le fil, et la [séparation du front](#sortie-de-ce-dépôt) en fait une dépendance. À faire : `protocol.md` doublé d'un schéma versionné (messages, clés de cellule) et des fixtures de conformance sorties de `frontend/react/src/testdata.ts` pour un dossier `conformance/` à la racine, joué par les deux côtés — aujourd'hui le garde-fou [`live.test.tsx`](docs/fr/frontend/testing.md) ne compare que front ↔ hôte de dev, demain deux dépôts. Un port TS aurait de plus besoin des mêmes suites de formules pour confronter la sémantique des valeurs (blank, erreurs, coercions) : c'est le même objet, déjà visé par le repli « compiler l'IR en JS » du [full-player](#plus-tard).

## Frontend à rendre

Le moteur tient l'état et le publie ; `pp-canvas dev` sert le front à la même origine que son WebSocket ; le front rend la sous-fenêtre, les contrôles modernes et les classiques du catalogue ([support](docs/fr/support.md#contrôles-rendus)), écarts restants au player de Power Apps dans leurs limites.

- **Passe de vérification manuelle** du front, contrôle par contrôle contre le player.

Tous les contrôles du catalogue sont rendus, hors non supportés ; tout ce qui a été relevé au player est reporté. Les mesures qui manquent encore — rendu et moteur — se relèvent dans la fiche de relevé de [la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas), avec les mêmes règles de relevé et de fixture.

## Distribution

- **Binaire `osx-arm64` jamais lancé** : seule cible sans preuve d'exécution — publié depuis Linux, non signé, donc Gatekeeper et attribut de quarantaine au téléchargement. `win-x64` et `linux-x64` sont validés sur l'artefact téléchargé : version, suite Test Studio identique au build local (mêmes cas, même code de sortie), `dev` avec app et lancé seul (page, `/fs`, `/app`, médias, garde-fou de traversée) ; le binaire est self-contained, et `linux-x64` a été joué sous Debian sans .NET (WSL).
- **Intégration continue vérifiée sur Forgejo** : `.github/workflows/`, lu par les deux forges (Forgejo en repli) : tests sur Windows et Linux (runners self-hostés) et runtime canvas contre Dataworld, verts ; la release sur étiquette `v*` a joué son premier cycle (`v0.2.0` : gate sur la version, suites rejouées, trois binaires publiés et attachés). Reste hors CI le mode direct (`--env`, tests `Live` sur des environnements réels), le seul à demander des secrets.
- **Cadre juridique** : licence du projet, contenus relevés sur Studio et le player (catalogue, icônes, fixtures), marques et conditions d'utilisation de Studio, à trancher en lisant les conditions ([Et autour](#et-autour-prospectif)). La non-affiliation et les notices tierces sont posées ([README racine](../README.md)).

## À combler

Manques de parité avec Power Apps qu'aucun plan ne porte, ou qu'un plan écarte explicitement, à prendre entre deux : aucun pour l'instant.

## Plus tard

**Full-player en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur) — le player emporte la lib, il n'y a plus d'hôte local entre les deux. L'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le studio et le full-player partagent le même moteur ; seul l'hôte change (transport, authentification). C'est déjà la forme de la lib : aucun moteur d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par ports. À vérifier le moment venu : `Pp.PowerFx` sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/fr/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`), resize continu d'une app réactive à nombreuses formules liées à `App.Width` (la file fusionne les tailles en attente ; le coût d'un recalcul reste à mesurer). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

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

L'`id` est la cible du contrôle (`Label1`, dans une galerie `lblNom#@3`, à échapper par `CSS.escape`), comme en v1. Risque : _hyperscript est peu répandu et se lit mal au-delà de quelques lignes. À vérifier avant de la promettre : les Web Components Fluent couvrent-ils tous les contrôles modernes que couvre React v9 ?

**Autres sources de données** : hors Dataverse, SharePoint, SQL Server, Excel et connecteurs WADL, une source n'est connue que par son nom, non typée ([support de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md)). Chaque type de source se type et se branche à part, au besoin d'une app.

## Pièges

- **Délégation** : une source simulée doit sélectionner les mêmes lignes que la vraie, sinon un test peut réussir à tort — d'où les tests en direct qui comparent les deux, à étendre avec chaque nouvelle fonction déléguée ([testing](docs/fr/testing.md#tests-de-lhôte)).
- **Réponses simulées** : vérifiées d'après les types de la WADL, pas d'après le comportement du service (champs remplis, erreurs) : un test en direct (`--env`) reste la référence.
- **Rendu des contrôles classiques** : sans Fluent, réimplémentés d'après WinJS ; la fidélité visuelle (styles, tailles, comportements du player) se vérifie contrôle par contrôle contre Studio. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

# Roadmap du runtime canvas

Ce que l'on **va** faire, pour l'hôte et le front de ce dépôt. Ce qui existe déjà : [README](README.md) (présentation) et [docs](docs/fr/) (la technique, au présent) ; les limites de parité du moteur : [support de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md), celles du rendu : [docs/support.md](docs/fr/support.md). Une capacité se démontre sur une fixture, et ses comportements sont relevés et reproduits, avant de la tenir pour faite — un reste ne quitte son plan que par décision explicite.

## Cible

Le runtime complet : le moteur (la lib [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas)), réactif, qui pousse l'état vers un front ; un hôte par usage, et un nom par hôte — le [studio](#sortie-de-ce-dépôt) qui sert et pilote, le [player](#sortie-de-ce-dépôt) qui projette, le full-player dans le navigateur ([plus tard](#plus-tard)), le player-mobile ([à concevoir](#sortie-de-ce-dépôt)). Le moteur ne change pas d'un hôte à l'autre.

Le front ne fait que projeter l'état du moteur : rien d'évalué, pas de catalogue, rien d'anticipé ([frontend](docs/fr/frontend.md)). Contrôles modernes : mapping quasi 1:1 vers Fluent v9 ; classiques : CSS brut, comportement d'après [WinJS](https://github.com/winjs/winjs) (MIT, archivé), look relevé contre le player. Hors périmètre : composants PCF.

## Sortie de ce dépôt

Le moteur est sorti et publié ; il reste à faire sortir le reste. Ce dépôt est voué à se vider, puis à disparaître — `v0.2.0` est sa baseline (trois binaires, CI sur les deux forges). Les mouvements sont décidés ; leur ordre ne l'est pas.

**Le front part, la fenêtre seulement.** Il devient `pp-canvas-player` : un client mince, branché sur une app qui tourne déjà — il n'en ouvre aucune, n'en charge aucune, ne choisit rien. Le front extrait ne tient que la fenêtre de l'app : l'écran courant, les vues des contrôles, et tout le câblage du fil (`protocol.ts`, `keys.ts`, `store.ts`, `client.ts`, `runtime.tsx`, `render.tsx`, `views/`). Le cadre reste avec l'hôte, donc dans le studio : la sous-fenêtre (`frame.tsx`, `scale.ts` — poignées, zoom, `App.Width`/`App.Height`), le choix de l'app (`api.ts`, `host.tsx`), l'explorateur et le panneau des écrans (`explorer.tsx`, `screens.tsx`), le bandeau, la barre d'erreur, le thème du chrome ([frontend](docs/fr/frontend.md#modules)). Le cadre rend sa taille au moteur par `resize` : le studio devient consommateur du client du front extrait, rien de plus que le fil ne passe. Conséquences : le [contrat du fil](#contrat-du-fil) devient une dépendance de la séparation, plus une intention ; `live.test.tsx` compare deux dépôts au lieu de deux modules ; et ajouter un champ de message se paiera dans les deux.

**Dataworld part, en `pp-dataworld`.** La brique quitte ce dépôt comme le moteur l'a quitté : dépôt et lib propres, paquets sur le feed Forgejo, version épinglée chez les consommateurs, contenus livrés en fichiers libres. Le runtime canvas la consommera par HTTP comme il consomme un environnement Dataverse ([README](../README.md) : les briques sont indépendantes) ; `database/docs/` part avec elle.

**Le runtime de dev devient le studio.** Nom à vérifier (`pp-canvas-studio`). Le studio est un cadre, des outils, et la lib en backend — rien de plus. Tout son code est celui de l'hôte d'aujourd'hui, réutilisé, déplacé, pas réécrit : CLI, données réseau, service de la page, choix de l'app, panneau des écrans, Test Studio, session. Ce qu'il faut écrire, c'est l'édition — le front actuel ne fait que projeter l'état ([frontend](docs/fr/frontend.md)). En face, `pp-toolkit` reste la caisse à outils du développeur (solution, `pac`, validateurs, corpus) : le studio en est l'extension, pas le successeur — les deux ouvrent le même dossier `apps/<App>` et tapent dans le même catalogue, celui du paquet.

**Le player-mobile reste à concevoir.** Le moteur est le même, seul l'hôte change. La famille `Mobile` du catalogue est déjà rendue (`views/mobile.tsx`), et [écarts assumés](docs/fr/support.md#écarts-assumés) liste ce que le navigateur offre et qu'un portage doit reprendre (`BarcodeReader`, `Geolocation`, `NativePenInput`, `NativePdfViewer`, `Export`). La forme reste à choisir : coque native autour du binaire, WebView sur le full-player, ou .NET mobile consommant la lib.

## Contrat du fil

Le pas est fait pour le moteur (paquet, ports, suites de tests) ; il reste à faire pour le fil, et la [séparation du front](#sortie-de-ce-dépôt) en fait une dépendance. À faire : `protocol.md` doublé d'un schéma versionné (messages, clés de cellule), et des fixtures de conformance sorties de `frontend/react/src/testdata.ts` pour un dossier `conformance/` joué par les deux côtés — le garde-fou [`live.test.tsx`](docs/fr/frontend/testing.md) ne compare aujourd'hui que front ↔ hôte de dev. Un port TS demanderait en plus les mêmes suites de formules pour confronter la sémantique des valeurs (blank, erreurs, coercions) : c'est le même objet, déjà visé par le repli « compiler l'IR en JS » du [full-player](#plus-tard).

## Frontend à rendre

Le moteur tient l'état et le publie ; `pp-canvas-runtime dev` sert le front à la même origine que son WebSocket ; le front rend la sous-fenêtre, les contrôles modernes et les classiques du catalogue ([support](docs/fr/support.md#contrôles-rendus)), écarts restants au player de Power Apps dans leurs limites.

- **Passe de vérification manuelle** du front, contrôle par contrôle contre le player.

Hors cette passe, le travail restant sur les contrôles tient dans la [fiche de relevé de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/FICHE-RELEVES.md) : quatre mesures (ViewIn3D, ModernAttachments).

## Distribution

- **Binaire `osx-arm64` jamais lancé** : seule cible sans preuve d'exécution — publié depuis Linux, non signé, donc Gatekeeper et attribut de quarantaine au téléchargement.
- **Mode direct hors CI** : `--env` et les tests `Live` sur des environnements réels demandent des secrets ; ils restent joués en local.
- **Cadre juridique** : licence du projet, contenus relevés sur Studio et le player (catalogue, icônes, fixtures), marques et conditions d'utilisation de Studio — à trancher ([Et autour](#et-autour-prospectif)). Non-affiliation et notices tierces posées ([README racine](../README.md)).

## À combler

Manques de parité avec Power Apps qu'aucun plan ne porte, ou qu'un plan écarte explicitement, à prendre entre deux : aucun pour l'instant.

## Plus tard

**Full-player en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur) — le player emporte la lib, il n'y a plus d'hôte local entre les deux. L'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le studio et le full-player partagent le même moteur ; seul l'hôte change (transport, authentification). C'est déjà la forme de la lib : aucun moteur d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par ports. À vérifier le moment venu : `Pp.PowerFx` sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/fr/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`), resize continu d'une app réactive à nombreuses formules liées à `App.Width` (la file fusionne les tailles en attente ; le coût d'un recalcul reste à mesurer). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

Repli si les mesures sont mauvaises : compiler l'IR en JS, comme Power Apps. Le typage reste en C# ; le coût est une seconde implémentation de la sémantique des valeurs (blank, erreurs, coercions) et de la bibliothèque, vérifiée par les mêmes suites de tests.

**Autres sources de données** : hors Dataverse, SharePoint, SQL Server, Excel et connecteurs WADL, une source n'est connue que par son nom, non typée ([support de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md)). Chaque type de source se type et se branche à part, au besoin d'une app.

## Et autour (prospectif)

Un runtime local fait tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, sites sans connexion) : `Pp.PowerFx` est MIT, l'utiliser dans un exécutable local est un droit écrit. Restent propriétaires et hors de portée : les connecteurs, le rendu des contrôles, l'éditeur Maker, le service managé.

Ce qui reste à trancher avant tout argument commercial, en lisant les conditions : brancher Dataverse en direct hors Power Apps se facture à la capacité côté client, et éviter la licence Premium par utilisateur ne tient qu'à la licence Microsoft ([multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations)).

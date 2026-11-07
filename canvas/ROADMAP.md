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

Chaque dépendance qui change déclenche `onUpdate`, et le serveur pousse au front, en un lot par action, les valeurs changées : « Excel qui recalcule une cellule ». Le chemin d'un clic est celui de `Select(...)` dans les tests. Les deux usages en découlent : une preview (runtime et front), et les tests (le même runtime, sans front, avec les étapes en entrée). Le plan du front : [frontend/README.md](frontend/README.md).

## Étapes, dans l'ordre

1. **Base locale** à la place de Dataverse : DataWorld, service à part compatible avec la Web API ([database](../database/docs/database.md)), visé par `--dataverse http://localhost:5555`, sans jeton en local. Fait, `pp data` compris.
2. **Réactivité** : dépendances suivies par le runtime (`SetFormula` de `RecalcEngine` ne connaît que des noms de premier niveau, sans ligne de galerie ni instance de composant, ni l'état des contrôles) ; quand une UI écoute, `onUpdate` pour chaque valeur changée de l'écran courant après une action. Fait ([runtime](docs/engine/runtime.md#réactivité)).
3. **Runtime de dev** : un processus local qui reste lancé (ASP.NET Core, `pp-canvas dev <app>`), un WebSocket dans les deux sens vers l'UI ([protocole](frontend/protocol.md)). Dans l'ordre :
   1. *Moteur* : publication par lot en fin d'action (écran, lignes des galeries, sélection, propriétés) ; seulement les cellules invalidées, et les propriétés qui se rendent ; fenêtre des galeries ; en `Verify`, publication incrémentale comparée à un parcours complet ; saisie séparée de `OnChange` ; clic dans une ligne par son identité. Fait ([runtime](docs/engine/runtime.md#réactivité)).
   2. *Hôte* : `pp-canvas dev <app>`, WebSocket, file d'événements sérielle (le moteur n'est pas thread-safe ; frappes fusionnées par clé), valeurs en JSON, timers sur l'horloge réelle, état `busy` pendant une action lente. Fait ([hosting](docs/engine/hosting.md)).
   3. *À relever dans Studio* ([fiche](docs/fiche-saisie.md)) : quand `Text` et `OnChange` suivent la frappe selon `TriggerOutput` (moderne) et `DelayOutput` (classique) ; entrée changée par l'app ; combien de lignes une galerie charge d'abord. Fait, sauf une liste SharePoint ([À combler](#à-combler)).
4. **Frontend** : contrôles modernes sur Fluent d'abord, puis classiques réimplémentés d'après WinJS ([plan](frontend/README.md), [étapes](frontend/README.md#étapes-du-front)). Tranche 1 faite : squelette React + Fluent v9, client WS, store miroir, six contrôles ([`frontend/react/`](frontend/react/)).
5. **Distribution** : binaire autonome (`dotnet publish --self-contained -p:PublishSingleFile=true`), sans SDK.

Tables Dataverse et connecteurs sont lus et appelés par le runtime lui-même, sans les paquets Power Fx prévus pour : `Microsoft.PowerFx.Dataverse` (dernière version 1.3.2, mai 2025) est construit contre Power Fx 1.3.1 et ne se charge pas avec 1.8.1 (`DataverseDelegationParameters` : `TypeLoadException`), dépend des internes du moteur et passe par le SDK, pas par la Web API ; `Microsoft.PowerFx.Connectors` part de la description OpenAPI d'un connecteur, alors que l'app ne porte que sa WADL (celle de Studio). Power Fx 1.8.1 fournit l'abstraction de délégation (`IDelegatableTableValue`, `DelegationParameters`), pas la réécriture des formules en requêtes : elle est écrite dans le runtime (`Runtime.Delegation`), et servira aussi aux autres sources.

## À combler

Manques de parité avec Power Apps, hors étapes, à prendre entre deux (liste complète des limites : [docs/support.md](docs/support.md)) :

- **Relations N:N** : `ManyToManyRelationships` du `.msapr`, `Relate` / `Unrelate`, `ManyToMany` des données de test. Débloqué : DataWorld sert les associations N-N.
- **Thème** : `App.Theme` et les thèmes modernes sont typés, avec des valeurs fixes (rampe de marque par défaut de Fluent UI, Segoe UI). Reste, avec le front : les valeurs du thème choisi (`ModernThemes.json`, palette générée), les thèmes classiques, et leur traduction en thème Fluent.
- **Pagination sur SharePoint, et sur une recherche** : le runtime pagine toute galerie sur une table de l'app (100 lignes, puis 100 de plus quand la fenêtre approche de la fin) ; à relever dans Studio : une liste SharePoint, et si le chargement repart de 100 quand `Items` change (recherche, tri) — le runtime garde ses paquets ([fiche saisie](docs/fiche-saisie.md), cas 13).
- **Images de l'app** : les médias de l'app (`Image: =logo`) ne sont ni chargés ni servis ; à faire dans le runtime (chargement des médias des sources) et l'hôte (`/media/<nom>`, URL dans la valeur publiée). Une URL ou une data URI passe telle quelle.
- **Layout de l'app (Fixe/Réactif)** : `App.Width/Height/Size/DesignWidth/DesignHeight` et `Screen.Width/Height/Size` sont typés (`AppLoader.AppOutputs`) mais sans valeur — aucune formule dans `Src/`, et le runtime ne lit pas le `.msapr` `msapp/Properties.json` qui les porte (`DocumentLayoutWidth/Height`, `DocumentLayoutScaleToFit`, `DocumentLayoutOrientation`, `DocumentLayoutMaintainAspectRatio`, `ShowStatusBar` ; correspondance Studio relevée et vérifiée : pp-toolkit `reference/app-settings.md`). `Msapr.cs` ouvre déjà `Properties.json` (pour `LocalConnectionReferences`). À faire : régime Fixe, lire ces clés et publier le mode et les dimensions de conception dans le message `screen` (le front met à l'échelle) ; régime Réactif, un nouveau message remontant de taille de fenêtre (`viewport` sert déjà au défilement des galeries) branché sur `Screen.Width/Height`, `App.Width/Height` et `Screen.Size` d'après `App.SizeBreakpoints`.
- **Écritures à vérifier en direct** (`--env`, tests `Live`) : l'upsert Dataverse (`PATCH` sans `If-Match`, `DELETE …/$ref` d'un lookup vidé sur une ligne recréée) et `Patch` / `Remove` d'une ligne introuvable sur un connecteur tabulaire (pas d'upsert : l'erreur du service est rendue).

## Plus tard

**Runtime de prod en WebAssembly** : comme le player de Power Apps, le runtime tourne dans le client (navigateur), l'état de l'app y vit, l'UI reçoit `onUpdate` dans le même processus. Le runtime de dev et celui de prod partagent le même moteur ; seul l'hôte change (transport, authentification). D'où, dès maintenant : un moteur sans hypothèse d'hôte (ni réseau vers l'UI, ni fichiers, ni processus), entrées et sorties par interfaces. À vérifier le moment venu : Power Fx 1.8.1 sous WASM (taille, interpréteur ou AOT), authentification par MSAL.js à la place d'`Azure.Identity`, CORS de Dataverse et des connecteurs.

Précédents : Copilot Studio exécute Power Fx C# en WASM ; démos et hôtes tiers dans [références](docs/references.md). Le player de Power Apps, lui, exécute des formules compilées en JS.

Risques de performance, à mesurer sur un prototype : premier rendu d'un écran chargé (galerie de centaines de lignes : ne pousser que l'écran courant, virtualiser), interpréteur sans AOT sur les formules lourdes (`Filter`, `Sort` en mémoire), démarrage (téléchargement du runtime .NET), saisie poussée à chaque frappe (respecter `DelayOutput`). La frontière JS ↔ WASM elle-même ne passe qu'un événement et un lot de valeurs par action.

Repli si les mesures sont mauvaises : compiler l'IR en JS, comme Power Apps. Le typage reste en C# ; le coût est une seconde implémentation de la sémantique des valeurs (blank, erreurs, coercions) et de la bibliothèque, vérifiée par les mêmes suites de tests.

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

# Fiche — charger une app depuis la page web

Note de travail, pas une doc d'état. Objet : `pp-canvas dev` lancé sans argument (le `.exe`, ou `dotnet run`), et l'app choisie depuis la page — chemin collé, explorateur, ou package `.msapp` déposé. État actuel : [canvas/docs/engine/hosting.md](canvas/docs/engine/hosting.md), [canvas/docs/protocol.md](canvas/docs/protocol.md), suite : [canvas/ROADMAP.md](canvas/ROADMAP.md).

## Pourquoi ça ne marche pas aujourd'hui

Trois verrous, tous dans l'hôte — **le moteur n'y est pour rien** :

| Verrou | Où | Détail |
|---|---|---|
| L'app est chargée avant le serveur | `engine/src/Program.cs` | `AppLoader.Load(appDir)` puis `TestLoader.Load`, puis `DevServer.RunAsync(app, context, port)`. Une erreur de chargement = code de sortie 2, pas d'UI. |
| Le CLI exige l'app en positionnel | `engine/src/Program.cs` | `args is not [("test" or "dev") and var command, var dir, ..]` : `dev --port 5180` prendrait `--port` pour le dossier. |
| L'app est capturée dans les fermetures du serveur | `engine/src/Hosting/DevServer.cs` | `Find(app, name)` pour `GET /media/{name}`, `ServeAsync(socket, app, context, …)` pour `/ws`. Un seul `CanvasApp` par processus. |

Côté front, `main.tsx` ouvre `/ws` dès le chargement et `App.tsx` affiche « En attente du runtime… » tant que `layout` est nul : **l'état « aucune app » existe déjà visuellement**, il n'est pas atteint.

## Ce qui est déjà favorable

- `CanvasApp` est un enregistrement immuable, `Runtime` est créé par session, `DevSession` reçoit `app` et `context` en constructeur : retarder cette création ne touche pas le moteur.
- `RunContext.MediaUrl` est une fonction fournie par l'hôte : des URL de médias par app chargée ne demandent **aucun** changement moteur.
- `Msapr` lit déjà une archive zip (`Properties.json`, `References/Resources.json`, `Assets/Images/…`). Un `.msapp` porte les mêmes entrées sans le préfixe `msapp/` (vérifié sur `_upstream/themes-5-locked/…-document.msapp` : `Src\Screen1.pa.yaml`, `Properties.json`, `References\Themes.json`, `Assets\Images\*.png`).
- Le protocole WS (`docs/protocol.md`) n'a pas à changer si l'app est choisie **avant** l'ouverture du WebSocket.

## Les trois obstacles réels

**1. Un navigateur ne donne pas un chemin.** `<input type="file">` donne un `File` (du contenu, `name` sans chemin) ; `showDirectoryPicker()` (File System Access) donne des handles, pas des chemins, et seulement sur Chromium ; un dossier déposé donne des fichiers, pas leur emplacement. Donc :

- **champ texte** (coller `C:\Dev\MaApp`) → le moteur charge depuis **son** disque. Légitime ici : le runtime de dev tourne sur la machine de l'utilisateur. C'est la voie courte.
- **explorateur côté serveur** (`GET /fs?path=…` qui liste les dossiers) → seul moyen d'avoir un « Parcourir… » dans la page. Lecture seule, noms seuls, jamais de contenu de fichier.
- **téléversement du package** (`.msapp` déposé) → aucun chemin à connaître, marche aussi si le runtime n'est pas sur la même machine. Demande de savoir lire un `.msapp` (lot 4).

**2. Le chargement doit devenir différé, asynchrone et bavard.** `AppLoader.Load` est synchrone et peut être long (typage de toutes les formules) : à exécuter hors du thread d'E/S, avec un état « chargement » dans l'UI. Les erreurs (`DirectoryNotFoundException` « dossier Src absent », `InvalidDataException`, YAML invalide avec fichier et ligne) doivent arriver en JSON à la page, pas en code de sortie. `Catalog.Instance` (`_instance ??= new Catalog()`) n'est pas thread-safe : deux chargements simultanés peuvent le construire deux fois — passer par un `Lazy<T>`.

**3. La sécurité change de nature.** Aujourd'hui le serveur ne sert que l'app qu'on lui a donnée au lancement. Demain il charge **le chemin qu'une page web lui indique**. Or un WebSocket n'est pas soumis à la politique de même origine : n'importe quel onglet du navigateur peut ouvrir `ws://localhost:5180/ws`, et une page distante peut rebondir sur localhost (DNS rebinding). Sans garde-fou, elle pourrait faire charger un dossier au choix et lire les valeurs publiées. Garde-fous, dans cet ordre :

- **`Origin`/`Host` vérifiés** à la poignée de main WS et sur les points HTTP : allowlist `localhost:<port>` (+ `localhost:5173` pour Vite). C'est le garde-fou principal, il ne coûte rien au front.
- **Identifiants opaques** : les apps chargées et les médias sont servis sous un id aléatoire court (`/ws/<id>`, `/media/<id>/<nom>`) qui vaut capacité — impossible à deviner, et les `<img>` ne peuvent pas porter d'en-tête.
- **Cookie `SameSite=Strict`** posé sur `GET /` si on veut durcir (attention en dev Vite : la page est sur 5173, le cookie vient de 5180 — l'allowlist d'`Origin` couvre ce cas).
- L'écoute reste sur `localhost` uniquement (déjà le cas).

## Conception retenue

**Le chargement est une préoccupation d'hôte : il passe par HTTP, pas par le protocole WS.** `docs/protocol.md` reste intact (« une connexion = une app, lot de démarrage `ack: 0` »), et l'erreur de chargement est une réponse HTTP, triviale à afficher.

```
GET  /                     la page (WebAssets, inchangé)
GET  /app                  apps chargées : [{id, name, path, layout}]
POST /app {path}           charge → 200 {id, name, …} | 4xx {error}
POST /app/{id}/reload      recharge depuis le disque → nouvel état, mêmes id
DELETE /app/{id}           décharge
GET  /fs?path=…            (lot 3) dossiers fils + « est une app »
WS   /ws/{id}              la session, protocole inchangé
GET  /media/{id}/{nom}     les médias de cette app
```

- **Registre** dans `DevServer` : `ConcurrentDictionary<string, LoadedApp>` (id aléatoire → `CanvasApp`, `RunContext`, chemin, date de chargement). Une app chargée sert plusieurs onglets ; chaque WS garde son `Runtime` (l'état par UI ne change pas). Décharger les apps sans session, ou plafonner le registre : les médias vivent en octets dans `CanvasApp.Media`.
- **`RunContext` par app** : construit au chargement avec les options du processus (`--env`, `--dataverse`, `--libraries`) et `MediaUrl = name => $"/media/{id}/{name}"`. Le moteur ne voit rien.
- **`dev <app>` garde son comportement** : le CLI charge au démarrage, inscrit l'app au registre, et la page servie l'ouvre directement (`/?app=<id>` ou `GET /app` avec une seule entrée). « Une commande, une URL » reste vrai ; sans argument, la page s'ouvre sur l'accueil.
- **Recharger** tombe du même mécanisme : ça lève la limite documentée « Sources lues au lancement : relancer après une modification » ([canvas/docs/engine/hosting.md](canvas/docs/engine/hosting.md), [canvas/docs/protocol.md](canvas/docs/protocol.md)).

### Front

- `main.tsx` n'ouvre plus le WS à l'aveugle : il lit `GET /app` (et `?app=<id>` dans l'URL), puis ouvre `/ws/<id>`. Sans app → vue d'accueil.
- Vue d'accueil : champ chemin, apps récentes (localStorage), `GET /fs` en explorateur (lot 3), zone de dépôt d'un `.msapp` (lot 4), erreurs de chargement affichées.
- Bandeau : le chemin de l'app, un bouton **Recharger**, un bouton **Changer d'app** (referme le WS, revient à l'accueil). `Client.close()` existe déjà.
- Rien ne change en dessous : `Store`, `render.tsx`, `frame.tsx`, `theme.ts` reçoivent les mêmes lots.

### Variantes écartées

- **Message WS `{seq, open: "<chemin>"}`** : une seule route, mais le protocole d'état de l'app porterait alors le cycle de vie de l'hôte, `DevSession` devrait exister sans `Runtime`, et une erreur de chargement se confondrait avec une erreur de formule dans `error`. Écarté.
- **Téléversement seul** (pas de chemin) : robuste et portable, mais il exige de savoir lire un `.msapp` et interdit les bibliothèques de composants et `tests/` (absents du package). C'est le lot 4, pas un préalable.

## Le « package » : lire un `.msapp` directement

Aujourd'hui il faut un dossier dépaqueté (`pac unpack`). Lire le `.msapp` tel quel rejoint l'item ROADMAP « Export d'app hors solution » et rend le dépôt de fichier possible.

Conception : une source de fichiers derrière `AppLoader`.

```csharp
interface IAppSource {           // dossier dépaqueté, archive .msapp, ou flux téléversé
    IEnumerable<(string Name, Stream Content)> Sources();   // Src/*.pa.yaml
    Msapr? Archive { get; }                                 // Properties.json, References/, Assets/
}
```

`AppLoader.Load(IAppSource)` remplace `AppLoader.Load(appDir)` ; `Parse(string file)` devient `Parse(Stream, string nom)` (le message d'erreur YAML porte déjà le nom). `Msapr` s'ouvre sur l'archive elle-même quand la source est un `.msapp` (entrées sans préfixe), sur le `*.msapr` du dossier sinon.

Limites à assumer et à documenter : un `.msapp` ne contient **ni** `tests/` (donc ni données de test ni réponses simulées : `RunContext` vide, ou à fournir à côté) **ni** `libraries/` (composants de bibliothèque opaques, comme aujourd'hui quand la bibliothèque est introuvable). Le dossier d'export classique (`manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`) se traite en cherchant le `.msapp` — c'est exactement l'item ROADMAP.

## Découpage

| Lot | Contenu | Touchés |
|---|---|---|
| 1 | `dev` sans app ; registre ; `GET/POST/DELETE /app`, `reload` ; `/ws/{id}` ; `/media/{id}/{nom}` ; `Origin` vérifié ; `Catalog` en `Lazy` | `Program.cs`, `Hosting/DevServer.cs`, `Hosting/AppRegistry.cs` (nouveau), `Loading/Catalog.cs` |
| 2 | Accueil du front : champ chemin, récentes, erreurs, Recharger / Changer d'app | `main.tsx`, `accueil.tsx` (nouveau), `App.tsx`, `client.ts` |
| 3 | Explorateur `GET /fs` (dossiers, « est une app ») | `DevServer.cs`, accueil |
| 4 | `.msapp` direct (`IAppSource`), puis dépôt/téléversement ; dossier d'export classique | `Loading/AppLoader.cs`, `Loading/Msapr.cs`, `DevServer.cs`, accueil |

Chaque lot se démontre sur une fixture : lot 1 sur `fixtures/apps/Runtime` chargé par chemin (et un chemin invalide → l'erreur lisible), lot 4 sur un `.msapp` de `_upstream/themes-*` copié en fixture.

## Points à trancher

- **Options par app ou par processus ?** `--env`/`--dataverse`/`--libraries` viennent du CLI et s'appliquent à toute app chargée (simple). Les exposer dans l'accueil veut dire `DefaultAzureCredential` déclenché depuis l'UI (interaction possible) et une configuration par app : à garder pour plus tard.
- **Plusieurs apps en parallèle** (plusieurs onglets, apps différentes) : le registre le permet naturellement. Le vouloir explicitement change l'accueil (liste des apps ouvertes) et la politique de mémoire.
- **Persistance des apps récentes** : localStorage du front (rien côté moteur) ou fichier côté serveur (partagé entre navigateurs). Le localStorage suffit et garde le moteur sans état.
- **Jeton au démarrage** en plus de l'`Origin` : utile si le serveur doit un jour écouter au-delà de localhost ; sinon sur-ingénierie.

# Runtime de dev

Serveur local qui sert des apps à une UI : il rend le front construit (page et ressources, à la même origine), ouvre les apps qu'on lui donne — sur la ligne de commande ou depuis la page — et pousse l'état de chacune par WebSocket. `pp-canvas-runtime dev [<app>] [--port 5180] [--env <url> | --dataverse <url>] [--libraries <dossier>]`. Sans `<app>`, la page s'ouvre sur la vue app vide ; « Changer d'app » pose le panneau d'exploration des dossiers (`GET /fs`) sur la scène, sans quitter le cadre. Sans argument du tout (double-clic sur l'exe), la commande est `dev` : le navigateur s'ouvre sur la page dès que le serveur écoute, sauf en front à chaud (`--front-port`, où c'est Vite qui tient la page). Port demandé déjà pris : le suivant libre est pris (`port 5180 occupé, bascule sur 5181` au journal). Protocole : [protocol](protocol.md). [Retour](README.md)

Le moteur vient de la lib [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/) : ce qui suit décrit la voie d'entrée (`Apps.LoadAsync`) et ce que l'hôte branche (`RunContext`, `ITableStore`, `IConnectorService` — [données](data.md)).

## Fichiers

| Fichier | Rôle |
|---|---|
| `Apps.cs` | un chemin → l'app et son contexte d'exécution : le même chargement pour `test`, pour `dev <app>` et pour une app ouverte depuis la page |
| `Hosting/DevServer.cs` | Kestrel ; sert le front (`GET /` et ses ressources, via `WebAssets`), l'HTTP de l'hôte (`/app`, `/fs`), une session par WebSocket sur `/ws/<id>` (`DevSession`), les médias d'une app sur `GET /media/<id>/<nom>`, les images de ses tables sur `GET /image/<id>/…` et ses fichiers déposés sur `/blob/<id>` ; garde-fou d'origine ; langue de chaque requête |
| `Hosting/Blobs.cs` | fichiers déposés d'une app (`AddMedia`, `Attachments`) : URI `appres://blobmanager/…`, octets en mémoire |
| `Hosting/ImageDownload.cs` | téléchargement d'une image externe pour les mesures du moteur (`RunContext.Download`) |
| `Hosting/AppRegistry.cs` | les apps ouvertes : un id opaque par chemin, une app chargée une fois, rechargée sous le même id, fermée sur demande |
| `Hosting/Upload.cs` | le dépôt depuis la page : voie HTTP vers le cache par empreinte du chargeur ; le `.zip` d'export ouvre le `.msapp` unique qu'il contient |
| `Hosting/Folders.cs` | l'explorateur de la page (`GET /fs`) : les dossiers d'un chemin, marqués « app » quand `Src/*.pa.yaml` s'y trouve, et les fichiers `.msapp` (`package`, ouvrables tels quel) |
| `Hosting/WebAssets.cs` | front construit (`dist`), embarqué dans l'assembly sous `web/…` : table fermée chemin → octets, type de contenu par extension ; rien n'est lu du disque ni de l'URL telle quelle (aucune traversée de chemin possible) |
| `Hosting/DevSession.cs` | un `Runtime` par UI, file d'événements, messages descendants |
| `Hosting/JsonValues.cs` | valeurs Power Fx ↔ JSON |
| `Hosting/Log.cs` | journal du runtime de dev, synchrone, dans la langue du terminal |

## HTTP de l'hôte

Choisir une app est une préoccupation d'hôte, pas de l'app : cela passe par HTTP, et le protocole WebSocket ([protocol](protocol.md)) reste celui de l'état d'une app.

| Route | Effet |
|---|---|
| `GET /app` | les apps ouvertes : `id`, `name`, `path`, `loaded` |
| `POST /app` `{"path": …}` | charge ce chemin (ou retrouve l'app déjà ouverte pour ce chemin) → son `id` : dossier dépaqueté, `.msapp`, dossier d'export (manifest.json + `.msapp` unique), ou `.zip` de ce dossier. Refus → 400 et le message du moteur (`dossier Src absent`, YAML invalide avec fichier et ligne, archive sans `Src` ni `.msapp`, plusieurs `.msapp`, dossier illisible) |
| `POST /app/upload` | `.msapp` ou `.zip` d'export en octets bruts, nom dans `X-File-Name` : l'archive est mise en cache par empreinte (`<temp>/pp-canvas-msapp/<sha>/<nom>`) puis ouverte comme un chemin — redéposer le même fichier retrouve la même app ; ce cache est vidé au démarrage de `dev`. Garde-fous : 64 Mo sinon 413, nom sans `.msapp` ni `.zip` → 400 |
| `POST /app/<id>/reload` | relit le disque sous le même id ; les sessions ouvertes gardent leur état jusqu'à reconnexion |
| `DELETE /app/<id>` | décharge l'app |
| `GET /fs?path=…` | les dossiers de ce chemin (les racines sans `path`), marqués `app` s'ils sont ouvrables — `package` pour un fichier (`.msapp`, ou `.zip` **contenant** un `.msapp` unique : les autres zips ne sont pas listés) ; noms et chemins seulement, jamais le contenu |
| `GET /media/<id>/<nom>` | les octets d'un média de cette app |
| `GET /image/<id>/<table>/<clé>/<colonne>?size=thumbnail\|full&v=<version>` | l'image d'une ligne (colonne image Dataverse), téléchargée à la demande par le store de la table ; 404 sans image |
| `POST /blob/<id>` | un fichier déposé dans l'app (`AddMedia`, `Attachments`), octets bruts, nom dans `X-File-Name`, type dans `Content-Type` → `{"uri": "appres://blobmanager/<32 hex>/<n>"}` ; 64 Mo au plus par fichier et 256 Mo pour l'ensemble des fichiers de l'app, sinon 413 |
| `GET /blob/<id>/<n>` | les octets d'un fichier déposé ; `/blob` et `/blob/<n>` sans id : la seule app ouverte, comme `/ws` |
| `/ws/<id>` | la session d'une UI sur cette app ; `/ws` sans id ne répond que s'il n'y a qu'une app ouverte |

**Identifiants.** Un id est aléatoire (8 octets en hexadécimal) et vaut capacité : sans lui, ni session ni média. Deux apps ouvertes ne se partagent donc rien, et le chemin d'une app ne circule pas dans les URL.

**Chargement.** `AppRegistry` passe par `Apps.LoadAsync`, c'est-à-dire exactement ce que fait la CLI ([données](data.md#brancher-les-ports)) : chargement de la lib, données de test et réponses simulées, puis les sources en direct si `--env` / `--dataverse` sont donnés — ces options valent pour toute app ouverte par le processus. Un chargement à la fois (sémaphore) : deux ouvertures du même chemin ne lisent pas le disque deux fois. Le chemin est résolu une fois pour toutes ; une app déjà ouverte pour ce chemin est rendue telle quelle.

**Garde-fou.** Le serveur n'écoute que la boucle locale, mais un WebSocket n'est pas soumis à la politique de même origine : n'importe quelle page du navigateur pourrait s'y connecter et, depuis le panneau d'exploration, faire lire au processus le chemin de son choix. Toute requête dont le `Host` n'est pas la boucle locale (DNS rebinding), ou dont l'`Origin` n'est ni cette page ni le front de développement déclaré par `--front-port` (Vite, 5173 : passé par `dev.mjs`), est refusée (403). Une requête sans `Origin` n'est pas un navigateur (curl, bout d'essai) : elle passe. Une origine admise est renvoyée dans `Access-Control-Allow-Origin` : le front de Vite lit en `fetch` les fichiers servis sur le port du moteur (PDF.js : `SamplePdf`, médias, fichiers déposés).

## Front servi

`dist` de `frontend/react` est embarqué dans l'assembly sous `web/…` **s'il existe au build** : l'hôte ne construit jamais le front (pas de npm dans son build, Node.js non requis). `node publish.mjs` construit le front puis publie le binaire qui l'embarque, toujours à jour ; `-p:IncludeFrontend=false` exclut le front (release sans UI). Sans `dist`, `dev` démarre quand même et `GET /` dit comment le construire ; le message de démarrage le rappelle.

- `GET /` → `web/index.html` (`text/html; charset=utf-8`, `Cache-Control: no-store` : la page suit le binaire).
- `GET <ressource>` (ex. `/assets/app.js`) → les octets, type calculé par extension, `Cache-Control: no-cache` (noms stables — `build.rollupOptions.output` de `vite.config.ts` — le navigateur revalide à chaque page). `/licenses.md` : licences des dépendances du bundle, générées par Vite (`build.license`).
- La table est fermée : un chemin inconnu, ou une traversée (`/assets/../…`), répond 404 — la requête n'est jamais lue comme un chemin. Les routes littérales de l'hôte gardent la main sur leurs chemins. Pas de fallback SPA : le front n'a pas de routage client, `/` suffit (l'app ouverte est dans `?app=<id>`, que la page lit au démarrage).
- Le front se branche sur sa propre origine : servi par `dev`, la page, l'HTTP de l'hôte et le WebSocket sont sur son port ; en développement du front, Vite (`npm run dev`, 5173) tient la page et proxie `/app`, `/fs`, `/media`, `/blob` et `/ws` vers le moteur — deux voies égales une origine. `node dev.mjs` (racine de `canvas/`) lance les deux, arrêtés ensemble.

## Session

- Locale : chaque requête, et la session ouverte par `/ws`, prend la première langue de son `Accept-Language`, à défaut celle du terminal : fr-FR si c'est le français, en-US sinon (`DevServer.Language`). Elle vaut pour les refus de l'HTTP, les messages du moteur et la locale de l'app. Le front applique la même règle à `navigator.language`. Le journal reste dans la langue du terminal (`Log`).
- Un `Runtime` par UI (chaque onglet a l'état de son app) ; l'app est typée une fois à l'ouverture (types gardés par `AppRegistry`) et ses sessions partagent ces types, données de contexte comme pour `test` : données de test et réponses simulées, ou en direct. Deux onglets peuvent porter deux apps différentes.
- Démarrage : ouverture de l'écran, puis un message avec le layout de l'app (`app`), son thème moderne (`theme`) et tout l'écran (`ack` 0).
- File : événements traités un à un (le moteur n'est pas thread-safe). Une saisie qui suit une saisie en attente de la même cible la remplace ; un resize qui suit un resize en attente le remplace — une taille est un état, seule la dernière compte ; des hauteurs qui suivent des hauteurs en attente s'y ajoutent, la dernière par cible.
- Un message par événement traité : lots publiés pendant l'action (`OnUpdate`) fusionnés ; nouvel écran : seulement ce qui suit. `error` : erreur renvoyée par l'événement.
- Médias de l'app : servis sur `GET /media/<id>/<nom>` (octets et type de contenu du `.msapr`, nom exact ; 404 pour un média sans fichier, comme `SampleImage`). L'hôte donne au moteur une fonction d'URL (`RunContext.MediaUrl`), posée à l'ouverture de l'app avec son id : une valeur d'`Image` qui nomme un média arrive sur le fil comme cette URL (blank pour un média sans fichier), une URL ou une data URI telle quelle. Ressources d'exemple du player (`/ctrllib/…`, `RunContext.SampleUrl`) : le fichier du front au même chemin (`frontend/react/public/ctrllib/`), servi à la racine comme le reste du front ; sans fichier, blank. Le moteur ne construit aucune URL et ne lit aucun fichier : un autre hôte (WebAssembly en prod) sert les médias comme il veut, ou s'en passe et publie les noms.
- Images des tables : une colonne image Dataverse arrive en `SourceImage` (sa version) ; le moteur en fait deux liens d'image (miniature, format réel) que l'hôte change en URL (`RunContext.ImageUrl`) et sert sur `GET /image/<id>/…` en demandant les octets au store. La version est dans l'URL : une image modifiée change d'URL. Sans hôte, le moteur nomme le lien lui-même (`image:<table>/<clé>/<colonne>?size=…`).
- Fichiers déposés : gardés en mémoire avec l'app (`Hosting/Blobs.cs`, conservés au rechargement), chacun sous l'URI du player `appres://blobmanager/<id>/<n>` (identifiant fixe pour l'app, `n` croissant). L'hôte donne au moteur l'URL, le nom, le type et les octets d'une URI (`RunContext.Blob`) : une valeur d'`Image` qui en est une arrive sur le fil comme son URL `/blob/<id>/<n>`, et ses mesures se lisent sur ses octets ; joint à une ligne (colonne `{Attachments}`), il est écrit dans la source sous son nom et son type ; ailleurs (`AddMedia.Media`, `Attachments`), la valeur reste l'URI.
- Images externes : l'hôte télécharge pour le moteur l'image d'une URL http(s) dont il mesure les dimensions (`RunContext.Download`, `Hosting/ImageDownload.cs` : GET anonyme, 15 s, 30 Mo au plus ; échec : `null`, mesures à 0). Le moteur garde chaque image d'une session.
- `resize` : la taille de la sous-fenêtre rapportée par l'hôte alimente `App.Width/Height`, dont `Screen.Width/Height` dérivent par la formule par défaut de l'écran. En layout Fixe, les dimensions de conception sont reçues et le message est sans effet.
- `heights` : hauteurs rendues des contrôles à `AutoHeight` vrai, rapportées par l'hôte ; `Height` les vaut, arrondies.
- Thème : `App.Theme` est un record, il n'entre donc pas dans `props` ; sa valeur complète part dans `theme` au premier lot qui la publie, puis seulement quand elle change (une règle `App.Theme` de l'app, par exemple).
- `{"busy": true}` quand une action dure plus de 150 ms.
- Timers : horloge de session (temps écoulé depuis son début), avancée après chaque événement (démarrages, arrêts, échéances passées) ; réveil à la prochaine échéance, message avec `ack` `null` si quelque chose a changé.

## JSON

`Hosting/JsonValues.cs` traduit les valeurs Power Fx dans les deux sens ; le format sur le fil (valeurs, clés, champs, événements) est le [protocole](protocol.md), commun à toute UI. C'est la seule traduction entre le moteur et une UI : un autre hôte ou un autre front réutilise le même contrat.

## Limites

- Le rendu reste hors moteur : le front (servi par le runtime de dev, ou Vite en développement) se branche sur `/ws/<id>` et projette l'état ([frontend](frontend.md)).
- Front servi depuis l'assembly : après une modification du front, reconstruire `dist` (`npm run build`) et recompiler pour l'embarquer.
- Une app s'ouvre sous les quatre formes du chargeur ([README](../../README.md#lapp)) ; en archive, elle ne porte **ni `tests/` ni `libraries/`** : les données de test viennent à côté et les bibliothèques par `--libraries`, sinon leurs instances restent opaques.
- Une session garde l'app telle qu'elle était à sa connexion : après `reload`, les onglets ouverts doivent se reconnecter (le bouton « Recharger » de la page le fait).
- Les apps ouvertes restent chargées jusqu'à `DELETE /app/<id>` ou l'arrêt du processus : leurs médias pèsent en mémoire.

## Étendre

- Route de l'hôte : une route littérale dans `DevServer` (elle garde la main sur le fourre-tout `/{**path}`), plus son appel côté front dans `api.ts` ([state](frontend/state.md#hôte-choisir-une-app)). Le garde-fou d'origine s'applique à toutes.
- Message vers l'UI : `DevSession` et `JsonValues`, puis le [protocole](protocol.md).
- Événement venant de l'UI : la file de `DevSession`, puis les événements du moteur, et le protocole.
- Forme d'app à ouvrir : `Apps.LoadAsync` — la CLI, `dev <app>`, le panneau d'exploration et le dépôt partagent cette voie ; une forme nouvelle se déclare dans la lib.
- Médias servis autrement : `RunContext.MediaUrl`, posée à l'ouverture de l'app ; le moteur ne construit aucune URL.

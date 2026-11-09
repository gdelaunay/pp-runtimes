# Runtime de dev

Serveur local qui sert une app à une UI : il rend le front construit (page et ressources, à la même origine) et pousse l'état par WebSocket. `pp-canvas dev <app> [--port 5180] [--env <url> | --dataverse <url>] [--libraries <dossier>]`. Protocole : [protocol](../protocol.md). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Hosting/DevServer.cs` | Kestrel ; sert le front (`GET /` et ses ressources, via `WebAssets`) à la même origine que le WebSocket `/ws` ; médias de l'app sur `GET /media/<nom>` ; une session par connexion |
| `Hosting/WebAssets.cs` | front construit (`dist`), embarqué dans l'assembly sous `web/…` : table fermée chemin → octets, type de contenu par extension ; rien n'est lu du disque ni de l'URL telle quelle (aucune traversée de chemin possible) |
| `Hosting/DevSession.cs` | un `Runtime` par UI, file d'événements, messages descendants |
| `Hosting/JsonValues.cs` | valeurs Power Fx ↔ JSON |

## Front servi

`dist` de `frontend/react` est embarqué dans l'assembly sous `web/…` (comme `reference/*.json`) quand il existe au build du moteur. Absent, `dev` démarre quand même et `GET /` dit comment le construire (`cd frontend/react && npm install && npm run build`) ; le message de démarrage le rappelle.

- `GET /` → `web/index.html` (`text/html; charset=utf-8`, `Cache-Control: no-store` : la page suit le binaire).
- `GET <ressource>` (ex. `/assets/index-<hash>.js`) → les octets, type calculé par extension, `Cache-Control: public, max-age=31536000, immutable` (les noms sont hashés par le build du front).
- La table est fermée : un chemin inconnu, ou une traversée (`/assets/../…`), répond 404 — la requête n'est jamais lue comme un chemin. Pas de fallback SPA : le front n'a pas de routage client, `/` suffit.
- Le front se branche sur sa propre origine (`ws(s)://location.host/ws`) : servi par `dev`, c'est le même port que `/ws` ; en développement du front, Vite (`npm run dev`, 5173) tient la page et proxie `/ws` vers le moteur — deux voies égales une origine.

## Session

- Un `Runtime` par UI (chaque onglet a l'état de son app), données de `RunContext` comme pour `test` : données de test et réponses simulées, ou en direct.
- Démarrage : `StartAsync`, puis un message avec le layout de l'app (`app`), son thème moderne (`theme`) et tout l'écran (`ack` 0).
- File : événements traités un à un (le moteur n'est pas thread-safe). Une saisie qui suit une saisie en attente de la même cible la remplace.
- Un message par événement traité : lots publiés pendant l'action (`Runtime.OnUpdate`) fusionnés ; nouvel écran : seulement ce qui suit. `error` : erreur renvoyée par l'événement.
- Médias de l'app : servis sur `GET /media/<nom>` (octets et type de contenu du `.msapr`, nom exact ; 404 pour un média sans fichier, comme `SampleImage`). L'hôte donne au `Runtime` une fonction d'URL (`RunContext.MediaUrl`) : une valeur d'`Image` qui nomme un média arrive sur le fil comme cette URL (blank pour un média sans fichier), une URL ou une data URI telle quelle. Le moteur ne construit aucune URL et ne lit aucun fichier : un autre hôte (WebAssembly en prod) sert les médias comme il veut, ou s'en passe et publie les noms.
- `resize` : la taille de la sous-fenêtre rapportée par l'hôte alimente `App.Width/Height`, dont `Screen.Width/Height` dérivent par la formule par défaut de l'écran, `Max(App.Width, App.MinScreenWidth)` (`Runtime.Layout`, atome `layout` ; dimensions de conception en Fixe, où le message est sans effet).
- Thème : `App.Theme` est un record, il n'entre donc pas dans `props` ; sa valeur complète part dans `theme` au premier lot qui la publie, puis seulement quand elle change (une règle `App.Theme` de l'app, par exemple).
- `{"busy": true}` quand une action dure plus de 150 ms.
- Timers : `Runtime.Clock` = temps écoulé depuis le début de la session ; après chaque événement, `AdvanceTimersAsync` (démarrages, arrêts, échéances passées) ; réveil à `NextTimerEnd`, message avec `ack` `null` si quelque chose a changé.

## JSON

Vers l'UI : vide → `null`, erreur → `{"error": …}`, texte, nombre, booléen, couleur → `#rrggbbaa`, date → `yyyy-MM-dd`, date-heure → ISO, enum → sa valeur, contrôle → son nom, record → objet, table → tableau (profondeur 3). Depuis l'UI : texte, nombre, booléen, `null` ; une date saisie en texte ISO est convertie au type de la propriété (`InputAsync`).

## Limites

- Le rendu reste hors moteur : le front (servi par le runtime de dev, ou Vite en développement) se branche sur `/ws` et projette l'état ([frontend](../frontend.md)).
- Front servi depuis l'assembly : après une modification du front, reconstruire `dist` (`npm run build`) et recompiler le moteur pour l'embarquer.
- Sources lues au lancement : relancer après une modification.

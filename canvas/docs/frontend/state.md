# État et transport

Tient le miroir de l'état publié par le runtime, et envoie les événements de l'UI. Format des messages : [protocole](../protocol.md). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/api.ts` | l'HTTP de l'hôte : ouvrir une app, lister celles qui sont ouvertes, explorer les dossiers ; `HostError` porte le message du moteur |
| `src/host.tsx` | `Host` : l'app branchée (ou la vue app vide, l'accueil en écran), le couple `Store`/`Client` qui va avec, le rechargement |
| `src/accueil.tsx` | l'accueil : champ chemin, apps ouvertes, récents, erreurs |
| `src/explorer.tsx` | l'explorateur de dossiers : un `Tree` Fluent alimenté par `GET /fs` à l'ouverture d'un nœud |
| `src/protocol.ts` | types des messages : `Batch` (descendant), `EventFields` / `Event` (montant), `Layout`, `ScreenTree`, `Value` |
| `src/keys.ts` | clés de cellule et cibles d'événement : formatage et lecture |
| `src/store.ts` | `Store` : miroir de l'état, `Status` |
| `src/runtime.tsx` | `RuntimeProvider`, `useRuntime`, `useStatus`, `useTarget` |
| `src/client.ts` | `Client` : WebSocket, `seq`, reconnexion |

## Hôte : choisir une app

Ce que la page fait avant et autour du protocole ([hosting](../engine/hosting.md#http-de-lhôte) pour les routes) :

- `api.ts` : `apps()`, `open(path)`, `reload(id)`, `close(id)`, `browse(path)`. Un refus arrive en `HostError` avec le message du moteur, affiché tel quel. `fetch` est injectable (tests).
- `host.tsx` : au démarrage, l'app de `?app=<id>`, sinon la seule ouverte (`dev <app>`), sinon la vue app vide — « Changer d'app » pose l'accueil sur la scène, barre visible, l'app branchée continuant de tourner derrière (le même bouton la referme). Brancher une app fabrique un couple `Store`/`Client` neuf sur `/ws/<id>` et écrit l'id dans l'URL ; le socket vit le temps de la session. Recharger relit les sources sous le même id, donc refait un couple neuf ; un échec débranche et affiche le message.
- `accueil.tsx` : le chemin se colle, se choisit dans l'explorateur, ou se reprend des apps ouvertes et des récents (gardés par le navigateur, `localStorage` — rien côté moteur). Un chemin refusé s'affiche en `MessageBar`, et ne devient pas un récent.
- `explorer.tsx` : les niveaux arrivent à la demande (`openItems` + `onOpenChange`) ; un dossier qui contient `Src/*.pa.yaml` porte son bouton « Ouvrir ». Le navigateur ne donnant aucun chemin de système de fichiers, c'est le moteur qui liste les siens — noms seulement.

## Clés

- Cellule : `[instance/]contrôle.Propriété[#ligne…]` (`cellKey`, `parseCellKey`).
- Cible (contrôle, galerie) : la même sans propriété (`targetKey`, `targetOfCellKey`) ; c'est aussi l'`id` DOM du contrôle.
- Identité de ligne opaque (`@n`, `clé=valeur`), jamais de `#`.

## Store

| Membre | Rôle |
|---|---|
| `apply(lot)` | applique un message du runtime en une fois, puis notifie |
| `getStatus()` | `Status` : `connected`, `busy`, `ack`, `error`, `screen`, `layout`, `theme`, `focus` ; nouvel objet à chaque lot |
| `get(clé)` | valeur d'une cellule |
| `rowsOf(clé)`, `selectedOf(clé)` | lignes et sélection d'une galerie ou d'une liste |
| `version(cible)` | numéro du dernier lot qui a touché la cible (0 : jamais) |
| `subscribe(f)` | abonnement à chaque lot (`useSyncExternalStore`) |

`apply` :

- `screen` présent : valeurs, lignes, sélections et numéros vidés (les valeurs de l'écran précédent ne comptent plus).
- Chaque valeur, liste de lignes ou sélection reçue est rangée, et sa cible prend le numéro du lot.
- `ack` numérique : retenu ; `null` (timer) : le précédent reste. `error` : celle du lot, sinon `null`. `screen` et `app` : gardés jusqu'au suivant.
- `focus` : `{ batch, target }` quand le lot porte `focus`, `null` sinon — un lot suivant qui n'en porte pas n'en pose plus, et la même cible dans deux lots donne deux objets (deux focus posés). Le front le lit par `useStatus` et pose le focus sur l'`id` du contrôle ([App.tsx](../../frontend/react/src/App.tsx)).

## Hooks

- `useStatus(sélecteur)` : re-rend quand la valeur sélectionnée change (comparaison par référence : sélectionner un champ, pas construire un objet).
- `useTarget(cible)` : re-rend quand un lot touche la cible ; les valeurs se lisent ensuite par `store.get`.
- Store et client viennent du `RuntimeProvider` : un test monte un couple frais, rien n'est global.

## Client

- `start()` : ouvre le socket ; `onopen` / `onclose` : `connected`. Après une coupure : nouvelle tentative au bout de `retryMs` (1 s), sauf après `close()`.
- `select`, `input`, `change`, `pick`, `viewport`, `resize` : un message numéroté (`seq` croissant, jamais remis à zéro), renvoie son `seq`. Socket fermé : événement perdu, avertissement en console.
- Message illisible du runtime : erreur en console, ignoré.
- Fabrique de socket injectable (4ᵉ paramètre) pour les tests.

## Étendre

- **Message descendant** : champ dans `Batch`, traité par `apply` ; statut global → `Status`.
- **Message montant** : variante d'`EventFields`, méthode du `Client`.
- Dans les deux cas : [protocol.md](../protocol.md) et `DevSession` côté runtime ([hosting](../engine/hosting.md)).

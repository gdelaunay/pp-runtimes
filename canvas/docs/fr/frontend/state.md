# État et transport

Tient le miroir de l'état publié par le runtime, et envoie les événements de l'UI. Format des messages : [protocole](../protocol.md). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/api.ts` | HTTP de l'hôte (ouvrir une app, lister les ouvertes, explorer les dossiers) et ses types d'erreur |
| `src/host.tsx` | `Host` : choisir et brancher l'app, recharger, déposer une archive — détail en [Hôte](#hôte-choisir-une-app) |
| `src/explorer.tsx` | panneau d'exploration des dossiers du moteur — détail en [Hôte](#hôte-choisir-une-app) |
| `src/protocol.ts` | types des messages : `Batch` (descendant), `EventFields` / `Event` (montant), `Layout`, `ScreenTree`, `Value` |
| `src/keys.ts` | clés de cellule et cibles d'événement : formatage, lecture, et construction d'une clé depuis sa cible (`cellOfTarget`) |
| `src/store.ts` | `Store` : miroir de l'état, `Status` |
| `src/runtime.tsx` | `RuntimeProvider`, `useRuntime`, `useStatus`, `useTarget`, `useRowTexts` |
| `src/client.ts` | `Client` : WebSocket, `seq`, reconnexion ; envoie les données de `SaveData` gardées à la connexion, joue les `effects` d'un lot après l'avoir appliqué ; options (`ClientOptions`) : délai de reconnexion, fabrique de socket, joueur d'effets, données gardées |
| `src/savedata.ts` | `SavedData` : données de `SaveData` d'une app, dans le `localStorage` (`browserSavedData`, une entrée par chemin d'app) ou en mémoire |
| `src/effects.ts` | `playEffect` : `Launch`, `Copy`, `Download`, `Print` sur le navigateur ([protocole](../protocol.md#ce-que-lui-doit-faire)) |

## Hôte, choisir une app

Ce que la page fait avant et autour du protocole ([hosting](../engine/hosting.md#http-de-lhôte) pour les routes) :

- `api.ts` : `apps()`, `open(path)`, `upload(file)` (dépôt d'un `.msapp`/`.zip`, octets bruts avec le nom en `X-File-Name`), `reload(id)`, `close(id)` (route exposée par l'hôte, sans appelant dans la page), `browse(path)`. Un refus arrive en `HostError` avec le message du moteur, affiché tel quel ; `HostUnreachable` dit que c'est le moteur qui n'a pas répondu du tout (l'explorateur remonte alors aux racines). `fetch` est injectable (tests).
- `host.tsx` : au démarrage, l'app de `?app=<id>`, sinon la seule ouverte (`dev <app>`), sinon la vue app vide — « Changer d'app » pose et referme le panneau d'exploration sur la scène, le cadre restant visible et vivant dessous. Brancher une app fabrique un couple `Store`/`Client` neuf sur `/ws/<id>` et écrit l'id dans l'URL ; le socket vit le temps de la session. Recharger relit les sources sous le même id, donc refait un couple neuf ; un échec débranche et affiche le message. Glisser un `.msapp` ou un `.zip` sur la page voile la scène et pose une carte centrée, au style des panneaux ([hôte](../engine/hosting.md#http-de-lhôte)).
- `explorer.tsx` : panneau flottant à gauche, du même style que les réglages à droite ; les niveaux arrivent à la demande (`GET /fs`, `openItems` + `onOpenChange`), une liste par niveau, les miettes ramènent en arrière, le navigateur garde le dernier dossier visité (`localStorage`) et le panneau s'y rouvre — un dossier disparu se dit, avec reprise aux racines. Dossiers dépaquetés (repérés à `Src/*.pa.yaml`), dossiers d'export, `.msapp` et `.zip` d'export sont ouvrables : bouton « Ouvrir » sur un dossier-app, un clic sur un fichier ouvre directement (on ne descend pas dans un fichier), le `.zip` portant une icône d'archive. Le navigateur ne donnant aucun chemin de système de fichiers, c'est le moteur qui liste les siens — noms seulement. Un chemin refusé à l'ouverture s'affiche en `MessageBar` sous le bandeau.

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
- `focus` : `{ batch, target }` quand le lot porte `focus`, `null` sinon — un lot suivant qui n'en porte pas n'en pose plus, et la même cible dans deux lots donne deux objets (deux focus posés). Le front le lit par `useStatus` et pose le focus sur l'`id` du contrôle ([App.tsx](../../../frontend/react/src/App.tsx)).

## Hooks et règles de lecture

- `useStatus(sélecteur)` : re-rend quand la valeur sélectionnée change (comparaison par référence : sélectionner un champ, pas construire un objet).
- `useTarget(cible)` : re-rend quand un lot touche la cible, et rend les valeurs **bornées à cette cible** — `read(propriété)`, `cell(propriété)` pour la clé de cellule (cible d'un `input`), `rowsOf()`, `selectedOf()`. Ces quatre accesseurs sont tout ce qu'une vue peut atteindre du store : pas de clé construite à la main, donc pas de moyen d'aller lire une autre cible par accident (`keys.cellOfTarget` fait l'inverse de `targetOfCellKey` : la propriété se glisse dans la cible, avant ses lignes).
- **Pourquoi cette borne** : les valeurs se lisent pendant le rendu, hors du snapshot de `useSyncExternalStore` ; la fraîcheur ne tient qu'à l'abonnement. Lire la cible d'à côté afficherait un état périmé, sans erreur ni signe visible — le typage et la structure l'interdisent plutôt qu'une règle à relire.
- **Besoin d'une autre cible** (un `Form` qui regarde l'`Item` de sa galerie, une carte qui lit le `Selected` d'un parent) : s'y abonner aussi, par un second `useTarget` posé en haut du composant. Un nombre de cibles variable — une par ligne d'une galerie — ne se boucle pas (règle des hooks) : c'est alors un composant enfant par cible, comme `ControlNode`. Exception : une propriété dont le contrôle a besoin sur toutes ses lignes pour les disposer (`GroupBy` de `ModernCardGallery`) se lit par `useRowTexts(cible, lignes, propriété)`, en texte, en un seul abonnement.
- Store et client viennent du `RuntimeProvider` : un test monte un couple frais, rien n'est global.

## Client

- `start()` : ouvre le socket ; `onopen` / `onclose` : `connected`. Après une coupure : nouvelle tentative au bout de `retryMs` (1 s), sauf après `close()`.
- `height(cible, px)` : hauteur rendue d'un contrôle à `AutoHeight` vrai (`useAutoHeight`, `measure.ts`) ; celles d'une même tâche partent en un message `heights`.
- `select`, `input`, `change`, `pick`, `playback`, `viewport`, `resize` : un message numéroté (`seq` croissant, jamais remis à zéro), renvoie son `seq`. Socket fermé : événement perdu, avertissement en console.
- Message illisible du runtime : erreur en console, ignoré.
- Fabrique de socket injectable (4ᵉ paramètre) pour les tests.

## Étendre

- **Message descendant** : champ dans `Batch`, traité par `apply` ; statut global → `Status`.
- **Message montant** : variante d'`EventFields`, méthode du `Client`.
- Dans les deux cas : [protocol.md](../protocol.md) et `DevSession` côté runtime ([hosting](../engine/hosting.md)).

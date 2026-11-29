# Protocole UI ↔ runtime

Contrat entre une UI et le runtime de dev ([hosting](hosting.md)), le même pour tout front. Le moteur tient l'état de l'app ; l'UI affiche ce qu'il publie et renvoie les événements de l'utilisateur. [Retour](README.md)

## Connexion

```
dotnet run --project engine/src -- dev [<dossier de l'app>] [--port 5180]
```

WebSocket sur `ws://localhost:5180/ws/<id>`, messages texte en JSON. L'id est celui de l'app ouverte : la page la choisit par HTTP (`POST /app`) avant de se brancher ([hosting](hosting.md#http-de-lhôte)) ; `/ws` sans id ne répond que s'il n'y a qu'une app ouverte. Chaque connexion a son propre état de l'app (deux onglets : deux états, éventuellement deux apps différentes). À la connexion, le runtime démarre l'app (`App.OnStart`, écran de départ) et envoie tout l'écran.

## Une origine

`pp-canvas-runtime dev` sert le front, l'HTTP de l'hôte **et** le WebSocket à la même origine : `GET /` (et ses ressources, voir [hosting](hosting.md#front-servi)), `/app`, `/fs`, `/media/<id>/<nom>`, `/image/<id>/…`, `/blob/<id>` et `/ws/<id>`. Le front se branche sur sa propre origine. En développement du front, Vite (`npm run dev`, `http://localhost:5173`) tient la page et proxie ces mêmes chemins vers le moteur : voie équivalente, une seule origine pour le front.

## Messages du runtime

Un message par événement traité, avec ce qui a changé pendant l'action ; un message à l'échéance d'un timer si quelque chose a changé.

| Champ | Présent | Sens |
|---|---|---|
| `ack` | toujours | `seq` de l'événement traité ; 0 : démarrage ; `null` : échéance d'un timer |
| `busy` | toujours | `false` ; un message `{"busy": true}` seul est envoyé quand une action dure plus de 150 ms |
| `app` | démarrage | réglages d'affichage de l'app : mode (`Fixed` : le canvas de conception est mis à l'échelle ; `Responsive` : il suit la sous-fenêtre), dimensions de conception, ratio verrouillé, barre de statut, nom d'affichage (`name` : `AppName` de `Resources/PublishInfo.json`, à défaut `Name` de `Properties.json`, que l'archive encode en base64), écrans de l'app dans l'ordre (`screens`, pour le panneau des écrans de l'hôte) |
| `theme` | démarrage, puis thème changé | thème moderne de l'app : le record `App.Theme` tel quel — `Name`, `Font` (liste CSS) et `Colors` (les 16 teintes `Darker70`…`Lighter80` et `PrimaryForeground`) |
| `focus` | action ayant joué `SetFocus` | cible du focus : clé de contrôle (`txtNom`, `btnOk#@3`, `cmpA/txtSaisie`) — le front la designe et y pose le focus |
| `effects` | action ayant joué `Launch`, `Copy`, `Download`, `Print`, `SaveData`, `ClearData` ou `Notify` | effets sur le navigateur, dans l'ordre : `{kind, value?, replace?, data?, type?, timeout?, once?}` — `launch` (URL, paramètres compris ; `replace` : à la place de la page), `copy` (texte), `download` (URL), `print`, `save` (nom, lignes en `data`), `clear` (nom ; absent : toutes les données de l'app), `notify` (texte ; `type` : `Information`, `Error`, `Warning`, `Success` ; `timeout` en ms, 0 : jusqu'à la fermeture ; `once` : bandeau intégré du player, une fois par session — fermé, il ne revient pas) |
| `error` | si erreur | erreur de l'événement : cible inconnue, ligne disparue, formule en échec |
| `screen` | nouvel écran | arbre de l'écran ; le message porte alors tout l'écran, les valeurs de l'écran précédent ne comptent plus |
| `transition` | nouvel écran arrivé par une transition | `ScreenTransition` de l'arrivée (`Fade`, `Cover`, `UnCover`, `CoverRight`, `UnCoverRight`) : l'UI anime l'écran quitté et le nouveau ([support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md)) |
| `rows` | lignes changées | clé de galerie ou de liste → identités de **toutes** ses lignes chargées, dans l'ordre de `Items` ([paquets de 100](#ce-que-lui-doit-faire) pour une galerie sur une table) |
| `selected` | sélection changée | clé de galerie ou de liste → identités des lignes sélectionnées : une pour une galerie (aucune : galerie vide), plusieurs pour une liste à choix multiple (`ComboBox`) |
| `props` | valeurs changées | clé de cellule → valeur |

Hors lot, pendant une action : `{"confirm": {"id": 1, "message": "…", "title": "…", "subtitle": "…", "confirmButton": "…", "cancelButton": "…"}}`, la question de `Confirm` (options absentes : `null`, le front met ses textes par défaut, Confirmer et Annuler). L'action est suspendue jusqu'à la réponse `confirmed` ; son lot arrive ensuite, avec son `ack`.

Démarrage (app de test `Runtime`, extrait) :

```json
{ "ack": 0, "busy": false,
  "app": { "mode": "Fixed", "width": 640, "height": 1136, "maintainAspectRatio": true, "showStatusBar": false, "name": "PP Runtime - Canvas" },
  "focus": "txtNom",
  "theme": { "Name": "PowerAppsTheme",
    "Font": "'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif",
    "Colors": { "Darker70": "#061724ff", …, "Primary": "#0f6cbdff", …, "Lighter80": "#ebf3fcff", "PrimaryForeground": "#ffffffff" } },
  "screen": { "name": "Accueil",
    "elements": [
      { "name": "Accueil", "control": "Screen", "parent": null, "component": null },
      { "name": "txtNom", "control": "Classic/TextInput", "parent": "Accueil", "component": null },
      { "name": "btnAjouter", "control": "Classic/Button", "parent": "Accueil", "component": null },
      { "name": "lblTitre", "control": "Label", "parent": "Accueil", "component": null },
      { "name": "cmpA", "control": "CanvasComponent", "parent": "Accueil", "component": "cmpCompteur" } ],
    "components": { "cmpCompteur": [ { "name": "lblValeur", "control": "Label", "parent": "cmpCompteur", "component": null } ] } },
  "props": { "txtNom.Text": "Nouvelle", "txtNom.Width": 560, "txtNom.Height": 70, "txtNom.Fill": "#ffffffff",
    "txtNom.DisplayMode": "Edit", "btnAjouter.Text": "Ajouter", "btnAjouter.Size": 24,
    "lblTitre.Text": "Tâches (2) — Ana — 1", "lblTitre.Fill": "#00000000", "lblTitre.Visible": true,
    "cmpA/lblValeur.Align": …, "Accueil.Fill": null, "App.Width": 640, "Accueil.Width": 640 } }
```

Puis, après `{"seq": 2, "select": "btnAjouter"}` :

```json
{ "ack": 2, "busy": false, "props": { "txtNom.Text": "Nouvelle", "lblTitre.Text": "Tâches (3) — Ana — 1" } }
```

### Arbre d'un écran

- `elements` : l'écran, puis ses contrôles dans l'ordre des sources. `control` : type du catalogue ([`reference/controls.json`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/reference.md), sans version) ; `CanvasComponent` pour une instance de composant, dont `component` nomme la définition ; `null` : type inconnu. `variant` : la variante du YAML quand le contrôle en a une (galerie : `VariableHeight`, `BrowseLayout_Flexible_*`…), absente sinon.
- `components` : contrôles de chaque définition utilisée sur l'écran (leur `parent` remonte à la définition). Les valeurs d'une instance ont pour préfixe son nom : `cmpA/lblValeur.Text`.
- Les enfants d'une galerie (`parent` = la galerie, et leurs descendants) forment son modèle, répété pour chaque ligne. Une table de données (`DataTable`) et une grille moderne (`ModernDataGrid`) suivent les mêmes règles : leurs colonnes sont leur modèle (lignes, sélection, `viewport`, clés par ligne comme une galerie).

### Clés

| Clé | Forme | Exemples |
|---|---|---|
| cellule (`props`) | `[instance/]élément.Propriété[#ligne…]` | `lblTitre.Text`, `App.Width`, `Accueil.Fill`, `cmpA/lblValeur.Text`, `lblNom.Text#@3`, `txtSous.Text#@1#@7`, `cmpLigne/lblValeur.Text#@2` |
| galerie (`rows`, `selected`) | `galerie[#ligne…]` : identités des lignes des galeries qui l'englobent | `galItems`, `galSous#@1` |
| liste (`rows`, `selected`) | `[instance/]liste[#ligne…]` | `ddStatut`, `cmpA/ddChoix#@3` |
| ligne | identité de l'enregistrement : `clé=valeur` (clé primaire d'une table), sinon `@n` | `@3`, `pptst_ppprojetid=6f1c…` |

- Lignes de l'externe à l'interne : `txtSous.Text#@1#@7` est dans la ligne `@7` de `galSous`, elle-même dans la ligne `@1` de la galerie qui l'englobe. Contrôle d'un composant : les lignes des galeries qui englobent l'instance, puis celles des galeries du composant (`cmpLigne/lblValeur.Text#@2` : instance `cmpLigne` dans la ligne `@2`).
- Une identité est opaque et suit l'enregistrement : un tri, un ajout ou une suppression ne renomme pas les autres lignes, ne renvoie pas leurs valeurs ; seul `rows` change.
- Propriété d'une galerie : hors de ses lignes (`galItems.Height`), ou par ligne quand sa formule lit `ThisItem` (`galItems.TemplateFill#@3`).
- Contrôle du modèle d'une galerie : une propriété dont la valeur ne dépend pas de la ligne (défaut constant, thème, formule sans `ThisItem`) n'a qu'une clé, sans ligne (`lblNom.Color`), qui vaut pour toutes les lignes ; les autres ont une clé par ligne (`lblNom.Text#@3`). Une propriété est toujours de l'une ou l'autre sorte.

### Valeurs

| Power Fx | JSON |
|---|---|
| vide | `null` |
| erreur | `{"error": "message"}` |
| texte, nombre, booléen | tels quels |
| couleur | `"#rrggbbaa"` |
| date / date-heure / heure | `"yyyy-MM-dd"` / ISO 8601 / `"hh:mm:ss"` |
| enum, choix | sa valeur (`"Left"`, `"Edit"`) |
| contrôle, écran | son nom |
| image d'un média de l'app | l'URL que l'hôte lui donne (`/media/<id>/<nom>` en dev), `null` pour un média sans fichier ; ressource d'exemple du player (`SampleImage`, `/ctrllib/…`) : l'image de remplacement de l'hôte, `null` sans elle ; sans hôte, son nom |
| image d'un fichier déposé | l'URL que l'hôte lui donne (`/blob/<id>/<n>` en dev) ; les autres valeurs gardent l'URI `appres://blobmanager/<id>/<n>`, que l'UI résout de même pour l'image d'un `AddMedia` |
| record / table | objet / tableau (profondeur 3) |

Propriétés publiées : celles qui se rendent, de l'App, de l'écran courant et de ses contrôles. Pas les comportements (`OnSelect`…), ni les records et tables (`Items`, `Selected`, `AllItems` d'une galerie) — le thème de l'app, record lui aussi, a son propre champ `theme` — sauf `Items` d'une liste (`DropDown`, `ComboBox`, `Radio`, `ListBox`…) : tableau de ses lignes, dans l'ordre de `rows` ; sa sélection arrive dans `selected`, et `Item` d'un formulaire : record sans ses colonnes de navigation (tables paresseuses d'une ligne de source), ou `null` — le front affiche alors le chargement. Une propriété sans valeur arrive à `null`. Les tables ne passent pas sur le fil, `App.SizeBreakpoints` comprise ([Limites actuelles](#limites-actuelles)).

Le front utilise les valeurs publiées pour le focus et les noms accessibles : `TabIndex` (les classiques seulement — les modernes ne l'ont pas), `AccessibleLabel`, `ContentLanguage`, `Live` et `Role` (le seul `Label`), `FocusedBorderColor` et `FocusedBorderThickness` ([rendering](frontend/rendering.md#focus-et-noms-accessibles)).

## Messages de l'UI

`seq` : numéro croissant, renvoyé dans `ack`.

```json
{ "seq": 42, "input": "txtNom.Text#@3", "value": "Alph" }
{ "seq": 43, "change": "txtNom#@3" }
{ "seq": 44, "select": "btnOk#@3" }
{ "seq": 45, "pick": "cmbTaches", "ids": ["@1", "@2"] }
{ "seq": 46, "viewport": "galItems", "from": 0, "count": 60 }
{ "seq": 47, "resize": { "width": 800, "height": 600 } }
{ "seq": 48, "heights": { "lblTexte": 51.6, "lblNom#@3": 93.2 } }
{ "seq": 49, "playback": "audLecteur", "time": 2.1, "duration": 12.02, "paused": false, "event": "Start" }
```

| Message | Effet | Cible |
|---|---|---|
| `input` + `value` | saisie seule, sans `OnChange` | clé de cellule de la sortie d'un contrôle de saisie (`Text`, `Value`, `Checked`, `SelectedDate`…), seule propriété saisissable |
| `change` | `OnChange`, puis `OnCheck` / `OnUncheck` si la sortie est booléenne | contrôle et lignes, sans propriété |
| `select` | clic : `OnSelect` du contrôle, qui sélectionne sa ligne ; galerie (`galItems#@3`) : sélectionne la ligne, puis son `OnSelect` | contrôle et lignes |
| `pick` + `ids` | choix dans une liste : `Selected` (la première), `SelectedItems` pour un choix multiple ; puis `OnChange` si la sélection a changé. Grille moderne et galerie de cartes : lignes cochées (la dernière ajoutée est `Selected`) | clé de liste ou de grille ; `ids` : identités de ses `rows` |
| `navigate` | écran choisi dans le panneau des écrans de l'hôte : `Navigate`, sans transition | nom de l'écran |
| `record` [+ `audio`] | enregistrement d'un `Microphone` : sans `audio`, il démarre (`OnStart`) ; avec, il s'arrête (`Audio`, puis `OnStop`) | clé du micro ; `audio` : l'enregistrement en data URI |
| `locate` + `values` | position et état du suivi d'un contrôle `Geolocation` : ses sorties (`latitude`, `isTracking`, `trackingStatus`…), converties à leur type ; une clé inconnue est ignorée | clé du contrôle ; `values` : `{ sortie: valeur }` |
| `scan` + `codes` | codes lus par un lecteur de codes-barres : `BarcodeReader`, `Barcodes` puis `OnScan` et `OnChange`, `codes` vide : scan annulé, `OnCancel` ; `Barcode` (legacy), `Text` : le dernier code | clé du lecteur ; `codes` : `[{value, type}]` |
| `sort` + `column` + `descending` | tri d'une grille moderne sur une colonne ; `column` `null` : l'ordre de `Items` ; `rows` arrive réordonné | clé de grille ; `column` : nom du contrôle colonne |
| `search` + `text` | recherche d'une grille moderne `Searchable` : `rows` n'arrive qu'avec les lignes qui contiennent le texte (sous-chaîne, sans la casse, toutes les colonnes) ; `text` vide : toutes | clé de grille |
| `files` + `items` | fichiers d'un dépôt, chacun `{ name, value }` (`value` : l'URI `appres://blobmanager/…` rendue par `POST /blob`) : `AddMedia` prend le dernier (`Media`, `FileName`, puis `OnChange`) ; `Camera` aussi, sa photo en data URI PNG (`Photo`, puis `OnSelect` ; aucun fichier : photo vide) ; `PenInput`, son dessin en data URI PNG après chaque trait (`Image`, sans événement) ; `NativePenInput`, sa capture validée (`Result`, `Status` « ok » ; aucun fichier : capture annulée, `Result` vide, `Status` « cancelled » ; sans événement) ; `Attachments` prend la liste entière (`Attachments`, puis `OnAddFile` si un fichier est apparu, `OnUndoRemoveFile` si une pièce enregistrée est revenue, `OnRemoveFile` si un a disparu) ; `ModernAttachments` de même, la liste entière aussi, et au-delà de `MaxAttachments` les fichiers en trop sont refusés (`LastError`, puis `OnError`) | contrôle et lignes |
| `stream` + `value` (+ `devices`) | image du flux d'une `Camera` en data URI PNG (`Stream`), `devices` (`{ name, id }`) pour `AvailableDevices` avec la première image ; puis `OnStream` à chaque image | contrôle |
| `playback` + `time` + `duration` + `paused` (+ `event`) | état d'un lecteur `Audio`/`Video` rapporté par le navigateur : `Time`, `Duration`, `Paused` ; `event` (`Start`, `Pause`, `End`) joue `OnStart`, `OnPause`, `OnEnd`. À chaque avancée de la lecture (`timeupdate`), aux métadonnées et à chaque événement | contrôle |
| `pdf` + `pages` (+ `error`, `page`, `zoom`, `state`) | ce qu'une visionneuse a lu. `PDFViewer` : `PageCount` à chaque document ouvert, puis `page` et `zoom` (`CurrentPage`, `ActualZoom`) quand l'UI les rapporte ; `state` : `OnStateChange` (deux fois au chargement) ; un échec n'envoie rien. `NativePdfViewer`, à la fermeture du calque : `PageCount`, `Status` « ok », `LastAction` « dismissed » ; avec `error` (« LoadFailed », « NoUrl ») : `Status` « error », `ErrorCode` | contrôle |
| `chart` + `item` + `series` | clic d'un graphique : élément (ligne d'`Items`) et série ; `item` -1, clic hors des données. Pose `Selected` et `SelectedItems`, puis `OnSelect` si la sélection change ([support](support.md#contrôles-rendus)) | contrôle |
| `model` | modèle d'un `ViewIn3D` chargé : joue `OnModelLoad` (une fois par chargement, rien si `Source` échoue) ([support](support.md#contrôles-rendus)) | contrôle |
| `pin` + `item` | clic d'une épingle d'un `ViewIn3D` : `item` est sa ligne d'`Items`. Pose `Selected`, puis joue `OnSelect` ([support](support.md#contrôles-rendus)) | contrôle |
| `viewport` | lignes visibles d'une galerie : `from` (0 = la première), `count` | clé de galerie |
| `resize` | taille de la sous-fenêtre de l'app : alimente `App.Width/Height`, dont `Screen.Width/Height` dérivent ; sans effet en `Fixed` | — |
| `heights` | hauteurs rendues des contrôles à `AutoHeight` vrai, en px de l'app : `Height` les vaut, arrondies à l'entier | cibles de contrôles (`AutoHeight` posé par l'app) |

`value` : texte, nombre, booléen ou `null` ; une date en texte ISO, convertie au type de la propriété.

Premier message de la connexion, sans `seq` : `{"storage": {"cache": [{"Nom": "a"}]}}`, les données de `SaveData` que le navigateur garde pour l'app (nom → lignes, sous la forme des valeurs du protocole ; `{}` sans données). La session attend ce message pour démarrer, de sorte que `LoadData` dans `App.OnStart` les lise ; `LoadData` les relit au type de la collection.

Réponse à `Confirm`, sans `seq` (ce n'est pas un événement, l'action qui l'attend est en cours) : `{"confirmed": 1, "value": true}` — `true` : Confirmer ; `false` : Annuler, Échap ou un clic hors de la boîte. Une session fermée pendant la question y répond `false`.

## Ce que l'UI doit faire

- **Appliquer un message en une fois** (une frame) : arbre, lignes, puis valeurs.
- **Lignes** : `rows` fait foi. Une ligne absente de la liste disparaît, avec ses valeurs ; une ligne déplacée garde les siennes (mêmes clés).
- **Fenêtre** : seules les lignes de la fenêtre et 10 de chaque côté ont des valeurs (50 au départ : 40 et la marge, ou autour de la ligne de `Default`). Au défilement, envoyer `viewport` avec les lignes au moins en partie visibles (`from` : la première, qui fait `VisibleIndex`) : les valeurs des lignes entrées arrivent dans la réponse, et la liste `rows` s'allonge si la galerie charge un paquet de plus.
- **Position** : `VisibleIndex` publié, une fois traité le dernier `viewport` envoyé (`ack` au moins égal à son `seq`), place la galerie : sa ligne en haut. Il vient du moteur au chargement (ligne de `Default`) et au rechargement (retour à 1).
- **Hauteur flexible** (variante `VariableHeight` ou `BrowseLayout_Flexible_*`, verticale) : chaque ligne à la hauteur de son contenu — le bas du contenu (max `Y + Height` de ses contrôles) mesuré sur le DOM, `TemplatePadding` en pas ; décalages cumulés, total = somme des pas (relevé galF : 81 + 122 + 164 + 185 = 552). La hauteur `AutoHeight` d'un libellé y est déjà (rapportée par `heights`, republiée par ligne). Une ligne non mesurée vaut `TemplateHeight`, qui reste nominal en formule. `VisibleIndex` place au décalage cumulé de sa ligne.
- **Paquets de 100** : une galerie sur une table de l'app (Dataverse, liste SharePoint, table SQL, tableau Excel) ne charge d'abord que 100 lignes, puis 100 de plus quand la fenêtre approche de la fin du dernier paquet — d'où l'envoi de `viewport` au défilement, sans attendre la fin. `rows` s'allonge alors, et `AllItemsCount` change (100, puis le reste). Aucun indicateur de chargement dans Studio : le défilement doit rester fluide. Une galerie sur une collection locale a toutes ses lignes d'un coup (`AllItemsCount` : 500 pour 500 lignes, relevé dans Studio).
- **Rechargement** : une écriture dans la table, un `Refresh` ou une requête changée ramènent le chargement à 100 et le défilement en haut — `rows` raccourcit et les valeurs des lignes au-delà disparaissent — pour une galerie **non triée**. Une galerie **triée** (`Sort`) ne se recharge pas : `rows` garde sa longueur et l'UI son défilement (la sélection est perdue côté moteur). La remise en haut arrive par `VisibleIndex`, revenu à 1 ; un `Items` changé sans rechargement (collection, formule) garde le défilement (relevé). Comportement relevé, divergences Studio / player : [support](support.md#galeries).
- **Saisie** (relevé dans Studio) : `TriggerOutput` (moderne) et `DelayOutput` (classique) arrivent comme les autres propriétés.

  | Contrôle | `input` | `change` |
  |---|---|---|
  | classique, `DelayOutput` faux | à chaque frappe | à Entrée et à la sortie du champ |
  | classique, `DelayOutput` vrai | après une pause de frappe de 0,5 s (relevé ; le délai repart à chaque frappe) | à Entrée et à la sortie du champ |
  | moderne, `TriggerOutput.Keypress` | à chaque frappe | à la sortie du champ (Entrée ne compte pas) |
  | moderne, `TriggerOutput.Delayed` | après une pause de frappe (~1 s) | à la sortie du champ (Entrée ne compte pas) |
  | moderne, `TriggerOutput.FocusOut` | à la sortie du champ (Entrée ne compte pas) | à la sortie du champ (Entrée ne compte pas) |

  Le runtime ne joue `OnChange` que si la sortie a changé depuis le dernier `OnChange` (ou depuis l'entrée) : `change` peut partir à chaque Entrée et chaque sortie. Une entrée (`Default`) changée par l'app remplace la saisie, sans `OnChange` ; la nouvelle valeur arrive dans `props`.
- **Sous-fenêtre de l'app** : le viewport de l'app est une sous-fenêtre de la page, pas la fenêtre du navigateur. En `Fixed`, le canvas des dimensions de conception est mis à l'échelle dedans. En `Responsive`, pas d'échelle : le canvas prend la taille de la sous-fenêtre et l'envoie en `resize` à chaque changement, au plus un envoi par image. Comportement du player (letterbox et bandes, échelle non recalculée au redimensionnement, pixels physiques) : [support](support.md#écran-et-sous-fenêtre).
- **Hauteur automatique** : un contrôle à `AutoHeight` vrai se rend à la hauteur de son contenu, que le moteur ne sait pas mesurer (texte, police, retours à la ligne). L'UI lui envoie sa hauteur rendue (taille de mise en page, hors mise à l'échelle) quand elle diffère, arrondie, de `Height` publiée ; les hauteurs d'une même image partent en un message. Une ligne de galerie non rendue n'a pas de hauteur rapportée : `Height` y vaut la déclarée.
- **Champ qui a le focus** : il garde sa valeur locale tant que ses événements sont en vol, et ignore les valeurs d'un message dont l'`ack` est antérieur à son dernier `seq` (sinon le texte saute pendant la frappe).
- **Focus demandé** : un lot qui porte `focus` pose le focus sur la cible nommée (les deux identifiants sont les mêmes : `[instance/]nom[#ligne…]`). Le moteur ne désigne que ce qui peut le recevoir — le player ne pose le focus sur une galerie, un contrôle hors tabulation (`TabIndex` négatif), un contrôle invisible ou d'un autre écran, et n'y met aucun modernes ([support](support.md#interaction)). `Navigate` ne le déplace pas ; au démarrage de l'app, aucun contrôle n'en est doté s'il n'y a pas de `SetFocus`.
- **Effets** : les `effects` d'un lot sont joués dans l'ordre, après son application : `launch` ouvre un nouvel onglet (ou remplace la page), `copy` écrit le presse-papiers, `download` passe par un lien `download`, `print` ouvre l'impression, `notify` pose un bandeau sous les autres, retiré après `timeout` ou à sa fermeture (`once` : une fois par session, le bandeau fermé ne revient pas) ; `save` et `clear` tiennent à jour les données de `SaveData` de l'app, gardées par le navigateur et renvoyées en `storage` à la connexion suivante.
- **Pas d'affichage anticipé** : un clic n'a d'effet qu'à la réponse ; le moteur est la seule source de l'état.
- `busy` : indicateur de chargement ; `error` : à journaliser (console).

## Côté runtime

- Une action à la fois (le moteur n'est pas thread-safe) ; une saisie qui suit une saisie en attente de la même cible la remplace, un resize qui suit un resize en attente le remplace (seule la dernière taille compte), des hauteurs qui suivent des hauteurs en attente s'y ajoutent (la dernière par cible).
- Une valeur n'est renvoyée que si elle change ; seules les valeurs dont une dépendance a changé sont relues ([réactivité](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/runtime.md)).
- `Select` et `SetProperty` des tests prennent le même chemin dans le moteur que `select`, `input` + `change` : le protocole ne demande rien de plus que les tests.
- Les messages du moteur (`error`) sont dans la langue du navigateur (`Accept-Language` de l'ouverture du WebSocket, [hosting](hosting.md#session)).

## Limites actuelles

- Images : les médias de l'app sont servis par l'hôte de dev (`GET /media/<id>/<nom>`) ; une valeur d'`Image` qui nomme un média arrive comme son URL, une URL ou une data URI telle quelle. Image d'une colonne Dataverse : son URL sur l'hôte (`/image/<id>/…`), miniature (`Value`) ou format réel (`Full`) ([support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md)).
- Thème : le champ `theme` porte le record `App.Theme` complet (rampe calculée par le moteur), que l'UI monte en thème Fluent pour l'app ([frontend/layout](frontend/layout.md)). Limites de parité des thèmes : [support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md).
- Tailles d'écran : `Screen.Size`, `Screen.Orientation`, `Screen.Width/Height` et `App.MinScreenWidth/Height` arrivent calculés. `App.Size` n'existe pas dans Power Apps, le protocole ne la porte pas ; la table `App.SizeBreakpoints` n'arrive pas sur le fil, le protocole n'envoie pas de table. Formules par défaut et relevés : [support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md).
- Sources lues à l'ouverture de l'app : le bouton « Recharger » de la page les relit (`POST /app/<id>/reload`), sans relancer le runtime ([hosting](hosting.md#http-de-lhôte)).

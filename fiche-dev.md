# Fiche de dev — relevés à faire

Note de travail, à supprimer quand elle est vide. Elle liste tout ce que le runtime et le front font **par déduction ou par hypothèse**, sans mesure contre Power Apps. Tout relevé fait sort d'ici.

**Méthode** : Power Apps Studio (coédition activée, app de test) et le player d'une app publiée ; lecture du JS du player si besoin ([canvas/docs/references.md](canvas/docs/references.md#player-power-apps-observé)). Les vérifications en direct passent par `--env` et les tests `LiveFact` ([tests du moteur](canvas/docs/engine/testing.md)).

**Quand un relevé est fait** : le comportement va dans [canvas/docs/support.md](canvas/docs/support.md), l'avancement dans [canvas/ROADMAP.md](canvas/ROADMAP.md), le détail de mise en œuvre dans la doc du module (`canvas/docs/frontend/`, `canvas/docs/engine/`). Les mentions « déduit », « approché », « à relever » disparaissent, et l'entrée est retirée d'ici.

| # | Relevé | Où | Bloque |
|---|---|---|---|
| 1 | Hauteur de la zone `ShowStatusBar` | Studio, player | rendu de la zone (étape 4.2) |
| 2 | Échelle du layout Fixe, délai du `resize` Réactif | Studio, player | rien, règle en place |
| 3 | Rendu de `DisplayMode.View` | player | rien, approché |
| 4 | Pause exacte de `DelayOutput` | player | rien, 0,5 s en place |
| 5 | Taille d'une `Classic/Icon` dans sa boîte | player | rien, règle en place |
| 6 | Tailles d'écran : ce que désigne `App.Size` ; `DocumentAppType` hors des deux valeurs vues | Studio | `App.Size` publié à `null` |
| 7 | Sélection après suppression : même position ou ligne suivante | Studio | rien, une règle en place |
| 8 | Pagination d'une galerie sur SharePoint, et après un changement d'`Items` | Studio | rien, 100 par 100 en place |
| 9 | Champs de base d'une ligne recréée | Studio | rien |
| 10 | Médias d'une app réelle : nom des entrées sous `Resources/Images`, rôle de `References/Resources.json` | Studio, export | nom d'un média dans les formules |
| 11 | Upsert Dataverse, et `Patch` / `Remove` introuvable sur un connecteur tabulaire | en direct | rien, à confirmer |

Le look détaillé des classiques (couleurs, tailles par défaut, pointillés `Dashed` / `Dotted`, états `Hover*` / `Pressed*` / `Focused*`) n'est pas listé ici : c'est l'étape 4.6 de la ROADMAP, relevé contrôle par contrôle.

## Front

### 1. Hauteur de la zone `ShowStatusBar`

- **Question** : en Fixe et en Réactif, quelle est la hauteur de la « zone de notifications de l'appareil » au-dessus du canvas ? `App.Height` et `Screen.Height` la retirent-elles ?
- **Aujourd'hui** : le drapeau est lu du `.msapr` (`Msapr.Layout`) et publié dans le champ `app` du démarrage ([protocole](canvas/docs/protocol.md)). Rien n'est rendu, et le canvas occupe toute la sous-fenêtre.
- **Relevé** : une même app avec `ShowStatusBar` activé puis désactivé (Paramètres → Affichage → « Afficher la zone de notifications de l'appareil »). Mesurer la bande en pixels ; afficher `App.Height & " / " & Screen.Height & " / " & App.Size` dans les deux états, à deux tailles de fenêtre ; noter où tombe un contrôle en `Y=0`.
- **Ça change** : `frame.tsx` (la bande), `scale.ts` si l'échelle porte sur la hauteur restante, `testdata.ts`, `render.test.tsx`, `browser.test.tsx`. Côté moteur, rien si `App.Height` reste entier ; sinon `Runtime.Layout.cs` et `RecalcTests.LayoutPublished`.

### 2. Échelle du layout Fixe, délai du `resize` Réactif

- **Question** : quand la fenêtre n'a pas le ratio du canvas de conception, le player réduit-il uniformément avec des bandes, étire-t-il sur chaque axe, ou rogne-t-il ? Le canvas est-il centré ou collé en haut à gauche ? En Réactif, à quel rythme `App.Width/Height` suivent-elles un redimensionnement ?
- **Aujourd'hui** : `fit()` réduit uniformément si `DocumentLayoutMaintainAspectRatio` est vrai, étire sinon ; `center()` centre. En Réactif, `frame.tsx` envoie `resize` après 150 ms sans changement. Déduit du player (ROADMAP, Pièges).
- **Relevé** : une app Fixe, ratio verrouillé puis non, dans le preview de Studio et le player, à trois tailles (plus étroite, plus large, même ratio). Mesurer la position et la taille affichées d'un Rectangle en `X=0, Y=0, 100 × 100`. En Réactif : confirmer l'absence d'échelle, et observer si un libellé `=App.Width` suit le glisser en continu ou à la fin.
- **Ça change** : `scale.ts` (`fit`, `center`), `scale.test.ts`, le délai dans `frame.tsx` ; la ligne « Échelle de la sous-fenêtre » des Pièges de la ROADMAP et l'avertissement de `docs/frontend/layout.md`.

### 3. Rendu de `DisplayMode.View`

- **Question** : en `View`, un contrôle change-t-il seulement de couleurs (`Disabled*`), ou aussi d'opacité, de curseur, de bordure ? Quelle différence visible avec `Disabled`, sur un Label, un bouton et une saisie ?
- **Aujourd'hui** : `chromeStyle` rend `View` par une opacité arbitraire de 0,6, et `Disabled` par les couleurs `Disabled*` avec `cursor: not-allowed`.
- **Relevé** : trois paires (Label, Classic/Button, Classic/TextInput) en `Edit`, `View` et `Disabled`, basculées par un bouton. Mesurer couleur de texte, fond, bordure et opacité (styles calculés dans le DOM du player), et noter le survol dans chaque mode.
- **Ça change** : `style.ts` (`chromeStyle`, peut-être `tone`), les cas `DisplayMode` de `style.test.ts` et `render.test.tsx`, la ligne `DisplayMode` de `support.md#rendu`.

### 4. Pause exacte de `DelayOutput`

- **Question** : avec `DelayOutput` vrai, combien de temps sans frappe avant que `Text` change ? La pause repart-elle à chaque frappe ?
- **Aujourd'hui** : 500 ms, reprise à chaque frappe (`input.ts`, délai posé dans `TextView`). Le protocole note « ~0,5 s », relevé à l'œil dans Studio.
- **Relevé** : un champ à `DelayOutput` vrai et un libellé `=txtDiffere.Text`, plus un horodatage via `OnChange`. Taper à rythme régulier, puis faire des pauses de 300, 500 et 700 ms ; ou chercher la temporisation du TextInput dans le JS du player.
- **Ça change** : la constante de `controls.tsx`, `protocol.md` (« ~0,5 s »), `support.md#interaction`, `docs/frontend/rendering.md`.

### 5. Taille d'une `Classic/Icon` dans sa boîte

- **Question** : l'icône remplit-elle la boîte moins ses marges (`Padding*`), au plus petit des deux axes ? Et une boîte non carrée ?
- **Aujourd'hui** : le svg est réduit à `min(largeur − marges, hauteur − marges)` et centré (`IconView`).
- **Relevé** : une icône en 40 × 40, 80 × 40 et 40 × 80, marges à 0 puis à 10 ; mesurer la taille et la position du tracé dans le player.
- **Ça change** : `IconView` (`controls.tsx`), le cas « icône » de `render.test.tsx`, la ligne `Classic/Icon` de `support.md#rendu`.

## Moteur

### 6. Tailles d'écran

- **Question** : que désigne `App.Size` ? `DocumentAppType` prend-il d'autres valeurs que `Phone` et `DesktopOrTablet` (et que posent-elles comme minima et seuils) ?
- **Aujourd'hui** : les formules par défaut de l'écran sont celles relevées des contrôles publiés des exports (`Max(App.Width, App.MinScreenWidth)`, `Screen.Size` d'après `App.SizeBreakpoints`, `Screen.Orientation`), et l'App porte les minima et seuils que Studio pose selon son type. `App.Size` est publié à `null` : la propriété figure dans le catalogue hérité de pp-toolkit, mais dans aucune règle publiée d'un export ni dans la doc Microsoft. Un `DocumentAppType` inconnu prend les défauts téléphone.
- **Relevé** : dans Studio, afficher `App.Size` aux côtés de `Screen.Size` à trois largeurs de fenêtre ; ouvrir les `msapp/Controls/1.json` d'apps créées sur d'autres formats pour voir les valeurs de `DocumentAppType`, leurs minima et leurs seuils.
- **Ça change** : une valeur pour `App.Size` (`reference/app-screen.json`, `Runtime.Layout.cs`), `RecalcTests.LayoutPublished`, la puce « Tailles d'écran » de la ROADMAP.

### 7. Sélection après suppression : même position ou ligne suivante

- **Question** : quand l'enregistrement sélectionné disparaît, la sélection va-t-elle à la ligne à la même position, ou à la ligne qui suivait ? Dans les relevés, c'était la même ligne.
- **Aujourd'hui** : la ligne à sa dernière position (`Runtime.Galleries.cs`).
- **Relevé** : une galerie triée, la sélection sur l'avant-dernière ligne, puis on supprime une ligne **au-dessus**. Si on reste à la même position, la sélection passe à la dernière ligne ; si on suit la ligne suivante, elle reste sur la ligne qui suivait. Refaire sur la dernière ligne.
- **Ça change** : `Runtime.Galleries.cs`, son test, et la phrase « les deux règles restent à départager » de `support.md#galeries`.

### 8. Pagination d'une galerie sur SharePoint, et après un changement d'`Items`

- **Question** : sur une liste SharePoint, la galerie charge-t-elle aussi par paquets de 100 ? Quand `Items` change (recherche, tri), le chargement repart-il à 100 ?
- **Aujourd'hui** : 100 lignes, puis 100 de plus près de la fin, pour toute table de l'app (`PageSize` dans `Runtime.Controls.cs`). Le compteur n'est pas remis à 100 quand `Items` change.
- **Relevé** : une liste SharePoint de plus de 200 lignes, `CountRows(Galerie.AllItems)` affiché, puis défilement. Ensuite, une recherche liée à `Items` : relire le compteur avant et après défilement. Même chose sur Dataverse pour le second point.
- **Ça change** : `Runtime.Controls.cs` (remise à 100 sur changement d'`Items`), `support.md#galeries`, « Pagination sur SharePoint » dans À combler de la ROADMAP, la note SharePoint de l'étape 3.3.

### 9. Champs de base d'une ligne recréée

- **Question** : quand `Patch` recrée une ligne disparue à partir d'un enregistrement de base, quels champs de la base sont repris ?
- **Aujourd'hui** : les changements d'abord, puis les champs de la base, vides sinon.
- **Relevé** : une ligne lue dans une variable, supprimée, puis `Patch(T, variable, {Colonne: …})`. Lire la ligne recréée dans Studio, colonne par colonne.
- **Ça change** : le `Patch` d'une ligne recréée (`Runtime.Data.cs`, `canvas/docs/engine/tables.md`), son test, et la ligne « Non relevé dans Studio » de `support.md#tables`.

### 10. Médias d'une app réelle

- **Question** : sous quel nom Studio range-t-il un média dans l'archive — le nom d'origine (`Resources/Images/logo.png`) ou un identifiant ? Que décrit `References/Resources.json` ? Une formule cite-t-elle le nom du fichier sans extension, avec, ou transformé (espaces, accents, casse) ?
- **Aujourd'hui** : `Msapr.Media()` lit les entrées sous `Resources/Images/` et nomme chacune d'après le fichier sans extension (doc Microsoft, contrôle Image) ; `References/Resources.json` n'est pas lu. La seule image de test du dépôt (`logo.png` dans `Runtime.msapr`) est écrite à la main, comme le `Properties.json` de cette fixture.
- **Relevé** : dans Studio, ajouter trois médias d'un coup — un nom simple (`logo.png`), un nom avec espace et accent (`Mon Logo été.png`), un nom déjà pris par un contrôle ; publier, `pp pull`, et regarder l'archive (chemins des entrées, `References/Resources.json`) puis la formule que propose le contrôle Image pour chacun.
- **Ça change** : `Msapr.Media()` (source du nom), `Runtime.Controls.Media` (valeur ↔ média), `LoaderTests.Media`, « Images de l'app » dans À combler de la ROADMAP.

## En direct

### 11. Upsert Dataverse, et `Patch` / `Remove` introuvable sur un connecteur tabulaire

- **Question** : Dataverse accepte-t-il le `PATCH` sans `If-Match` d'une ligne absente (création avec sa clé), et le `DELETE …/$ref` d'un lookup déjà vide sur une ligne recréée ? Sur un connecteur tabulaire, que renvoie le service pour un `Patch` ou un `Remove` de ligne introuvable ?
- **Aujourd'hui** : upsert supposé (`DataverseStore.cs`), 404 du `$ref` ignoré ; sur un connecteur tabulaire, l'erreur du service est rendue telle quelle.
- **Relevé** : tests `LiveFact` sur gd-dev (Dataverse) et GOULWEN-DEV (SharePoint, SQL, Excel), une ligne supprimée entre la lecture et l'écriture.
- **Ça change** : `DataverseStore.cs` ou le connecteur, les tests `LiveFact` correspondants, « Écritures à vérifier en direct » dans À combler de la ROADMAP.

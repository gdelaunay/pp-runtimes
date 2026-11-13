# Relevés Studio — passe en cours

- Date : 2026-11-13
- Environnement : Développement (gd-dev), app « Relevés » (bac à sable), un écran par lot
- Conditions : tablette 1366×768, fr-FR, contrôles classiques (thèmes modernes désactivés)
- Lecture : valeur d'un `Label` évalué dans Studio (mode édition), pas au player publié

## Contexte critique

- **Lecture** : valeurs lues à l'écran en aperçu Studio (captures zoomées), pas via `Copy(JSON(…))`, sauf le `Selected` de galerie lu aussi au player publié. Les lecteurs d'aperçu devancent parfois d'un cran la valeur affichée : seules les valeurs stabilisées sont consignées.
- **Ordre des colonnes de `ModernDataGrid`** : rendu inversé par rapport au YAML collé ; non vérifié si c'est un effet du collage ou le comportement réel (`DataTable` n'est pas inversé).
- **Colonnes `ModernDataGrid` Boolean et Button** : rien ne s'affiche sans `FieldVariantName` ; les valeurs `"booleanColumn"`, `"buttonColumn"`, `"imageColumn"`, `"emailColumn"`, `"phoneColumn"`, `"urlColumn"`, `"currencyColumn"` sont des essais qui ont fonctionné, pas des valeurs lues dans la doc.
- **`ComboBox` / texte** : `Items` d'une liste de textes exige `DisplayFields` et `SearchFields` à `["Value"]`, sinon la liste est vide ; les relevés précédents sans ces propriétés sont à relire avec cette réserve.
- **Slider `OnChange`** : lu après la première navigation vers l'écran ; on ne distingue pas « au démarrage de l'app » de « au premier affichage de l'écran ».
- **Mesures par événements synthétiques** : clics et touches envoyés par Chrome ; le glissé n'est pas reproductible (Slider). Les flèches de `Radio` et `Rating` ont été confirmées avec une pause de 1 s entre geste et lecture.
- **Dataverse** : seules des soumissions rejetées ont été faites, aucun enregistrement créé dans `Contacts` ; les formulaires de test (Screen24, Screen32) restent dans l'app.
- **App « Relevés »** : écrans Screen22 à Screen32 ajoutés, version publiée démarrant sur `Screen31` (le `StartScreen` de l'éditeur est `Screen8`). Un `FluidGrid` (Screen27) porte une section ajoutée par erreur de clic.
- **Hors périmètre** : mesures DOM, voir `NOUVEAUX-RELEVES-DOM.md`.

## Lot 1 — `Size` par défaut des classiques (écran Screen22)

YAML posé (sans `Size`) ; un `Label` lit `<contrôle>.Size` :

```yaml
- cDP: { Control: Classic/DatePicker }
- cCMB: { Control: Classic/ComboBox, Items: =["p", "q"] }
- cTG: { Control: Classic/Toggle }
- cLB: { Control: ListBox, Items: =["a", "b"] }
- cTM: { Control: Timer }
- cDG: { Control: DataGrid }
- cLK: { Control: Lookup }
- cAT: { Control: Attachments }
- cAM: { Control: AddMedia }
- lS: Label, Text: ="dp=" & cDP.Size & " cmb=" & cCMB.Size & " tg=" & cTG.Size & " lb=" & cLB.Size & " tm=" & cTM.Size & " dg=" & cDG.Size & " lk=" & cLK.Size & " at=" & cAT.Size & " am=" & cAM.Size
```

Valeur lue : `dp=14 cmb=13 tg=13 lb=13 tm=13 dg=13 lk=13 at=13 am=11`

| Contrôle | Catalogue | Relevé | Verdict |
|---|---|---|---|
| `Classic/DatePicker` | 24 | 14 | ❌ contredit |
| `Classic/ComboBox` | 21 | 13 | ❌ contredit |
| `Classic/Toggle` | 21 | 13 | ❌ contredit |
| `ListBox` | 21 | 13 | ❌ contredit |
| `Lookup` | 21 | 13 | ❌ contredit |
| `DataGrid` | 21 | 13 | ❌ contredit |
| `Attachments` | 21 | 13 | ❌ contredit |
| `Timer` | 13 | 13 | ✅ confirmée |
| `AddMedia` | 11 | 11 | ✅ confirmée |

Même rapport que les mesures précédentes (21 → 13, 24 → 14 ou 15).

## Lot 2 — Hauteur automatique (écran Screen23)

YAML : `ModernText`, `ModernLink` (`Text`) et `HtmlViewer` (`HtmlText`, `<br>`), `AutoHeight: =true`, `Width: =140`, texte de 1, 2 et 4 lignes (`Char(10)` ou `<br>`), `Size` par défaut puis `Size: =20`. Lecture : `Label` `="mt1=" & mt1.Height & …`.

| Contrôle | 1 ligne | 2 lignes | 4 lignes |
|---|---|---|---|
| `ModernText`, `Size` défaut | 31 | 52 | 94 |
| `ModernText`, `Size` 20 | 38 | 66 | 122 |
| `ModernLink`, `Size` défaut | 31 | 52 | 94 |
| `ModernLink`, `Size` 20 | 38 | 66 | 122 |
| `HtmlViewer`, `Size` défaut | 35 | 58 | 104 |
| `HtmlViewer`, `Size` 20 | 48 | 84 | 156 |

`ModernText` et `ModernLink` : +21 par ligne (défaut), +28 par ligne (Size 20), plus 10 fixes. `HtmlViewer` : +23 par ligne (défaut), +36 (Size 20), plus 12.

### `Label` `AutoHeight` dans un conteneur auto vertical (`GroupContainer@1.5.0`, `AutoLayout`, 200×300)

Deux `Label` : `A1` (une ligne) et `B1⏎B2` (deux lignes). Lecture `Y/Height` et `Width`.

| `AlignInContainer` | A : Y/Height | B : Y/Height | Width |
|---|---|---|---|
| `Stretch` | 0/31 | 31/52 | 200 |
| `Start` | 0/31 | 31/52 | 150 (défaut du `Label`) |

### Enfant masqué dans un conteneur auto (`Visible: =false` sur le 1er enfant, 3 `Rectangle` 50×30, 80×40, 60×20)

| Direction | Mesure | Valeur |
|---|---|---|
| Horizontal | `X` des 2e et 3e enfants | 0 et 80 : l'enfant masqué sort du calcul, les suivants remontent ✅ |
| Vertical | `Y` des 2e et 3e enfants | 0 et 40 : idem ✅ |

## Lot 3 — Formulaires (écran Screen24)

Fixture : collection `Tx` (`ClearCollect(Tx, {Ta: "x", Tb: "y"}); Set(gI, First(Tx))`), `Form@2.4.4` `Classic` (`DataSource: =Tx`, `Item: =gI`) à deux `TypedDataCard@1.0.7` `ClassicTextualEdit` `Required: =true` (`Ta`, `Tb`, `Update: =dv<champ>.Text`), boutons `NewForm`, `EditForm`, `ViewForm`, `SubmitForm`, `ResetForm`. Lecteur : `Label` `="mode=" & Text(FxF.Mode) & " err=[" & FxF.Error & "]"`. Lecture à l'écran en aperçu Studio (capture zoomée). Modes lus : Edit = 0, New = 1, View = 2.

| Mesure | Séquence | Valeur lue | Verdict |
|---|---|---|---|
| Message à plusieurs champs | `NewForm`, `SubmitForm` (2 cartes requises vides) | `Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Ta, Tb ». Veuillez la corriger et réessayer.` (apostrophes typographiques ; une seule paire de guillemets, noms joints par `, `) ; même texte dans la bannière rouge de l'aperçu | ✅ jointure `, ` ; ❌ pas de guillemets par nom |
| `Error` après `EditForm` | échec en New, puis `EditForm` | message conservé, `mode=0` | ✅ survit |
| `Error` après `ViewForm` | échec en New, puis `ViewForm` | message conservé, `mode=2` | ✅ survit |
| `Error` après `NewForm` | échec en New, puis `NewForm` | message conservé, `mode=1` | ✅ survit |
| `Error` après `ResetForm` | échec, puis `ResetForm` | `err=[]`, `mode=0` (le mode repasse à Edit depuis New) | ➕ |
| `Error` d'une carte vide requise | affichée par `Parent.Error` | `Ta est obligatoire.` / `Tb est obligatoire.` | ✅ |


## Lot 4 — Classiques à l'aperçu (écran Screen25)

YAML : un contrôle par cas, un compteur `Set(n, n + 1)` par événement, trois `Label` lecteurs (`"Ks=" & nKs & …`). Lecture à l'écran en aperçu Studio, captures zoomées. Un clic ou une touche synthétique (Chrome) ; la capture peut devancer d'un cran le rafraîchissement des lecteurs, les valeurs ci-dessous sont les valeurs stabilisées.

### Cases, interrupteur, formes, icône

| Contrôle | Geste | Compteurs lus | Verdict |
|---|---|---|---|
| `Classic/CheckBox` | 2 clics | `OnSelect` 2, `OnCheck` 1, `OnUncheck` 1 | ✅ `OnSelect` se déclenche à chaque clic en plus d'`OnCheck`/`OnUncheck` |
| `Classic/Toggle` | 1 clic | `OnSelect` 1, `OnCheck` 1, `OnChange` 1 | ✅ |
| `Circle`, `Arrow`, `Classic/Icon` | 1 clic chacun | `OnSelect` 1 chacun | ✅ |
| `Circle`, `Arrow` en `DisplayMode.View` | 1 clic chacun | `OnSelect` jamais appelé | ✅ |
| Touche Espace sur `CheckBox` | — | ⛔ non relevé (touches synthétiques non fiables) | |

### Curseur et minuteur

| Mesure | Valeur lue |
|---|---|
| `Classic/Slider` `OnChange` au chargement (aperçu lancé depuis l'écran) | 1 fois pour le curseur par défaut, 2 fois pour celui à `Default: =30` (à vérifier : un seul écran, pas de navigation) |
| `Timer` `Duration` 4000 : clic 1 | démarre (`OnTimerStart` +1, `OnSelect` +1), l'affichage compte de `00:00:00` à `00:00:04` |
| `Timer` : clic 2 pendant le décompte | `OnSelect` +1, pas d'`OnTimerStart`, l'affichage revient à `00:00:00` et le décompte s'arrête (rien ne se termine 5 s après) |
| `Timer` : clic 3 | redémarre depuis 0 (`OnTimerStart` +1), `OnTimerEnd` +1 à la fin de la durée |
| `Timer.Start` lu après un clic | `false` (la propriété d'entrée n'est pas modifiée par le clic) |

Totaux après 3 clics : `OnSelect` 3, `OnTimerStart` 2, `OnTimerEnd` 1.

### Liste déroulante `Classic/DropDown`

| Cas | Résultat |
|---|---|
| `AllowEmptySelection: =true`, clic sur la ligne déjà choisie | la retire : `Selected.Value` blank, `OnChange` +1 ✅ |
| `Items` vide | aucune liste ne s'ouvre au clic ✅ |
| `DisplayMode.View` | clic sans effet, pas de liste, `OnChange` non appelé ✅ |

### `ListBox`, `Classic/Radio`, `Rating`

| Cas | Résultat |
|---|---|
| `ListBox` `SelectMultiple` faux, clic sur une ligne | remplace la sélection ; `OnChange` à chaque changement |
| `ListBox` `SelectMultiple` faux, clic sur la ligne déjà choisie | la garde (ne la retire pas) |
| `ListBox` `SelectMultiple` vrai, clics sur `c` puis `a` | `SelectedItems` = `c,a` : ordre des clics (comme le runtime) ✅ ; un second clic sur `a` la retire (`c`) |
| `Classic/Radio` flèches du clavier | ⛔ non concluant avec des touches synthétiques |
| `Rating` `Max: =8` | 8 étoiles rendues, clic sur la 7e : `Value` 7 ✅ |
| `Rating` `ShowValue: =true` | aucun texte de valeur n'apparaît ➕ |
| `Rating` clic sur la moitié gauche de la 3e étoile | `Value` 3 (pas de demi-étoile) ✅ |
| `Rating` flèche droite | `Value` +1 (relevé après un clic sur 1 : 2, à confirmer) |

### `HtmlViewer`

| Cas | Résultat |
|---|---|
| clic hors lien | `OnSelect` +1 ✅ |
| clic sur un lien (`<a href>`) | n'appelle pas `OnSelect` ; ouvre l'adresse dans un nouvel onglet ✅ |
| `DisplayMode.View` | clic sans `OnSelect` |
| `HtmlText: =Blank()` | zone vide ✅ |

### `Classic/DatePicker`

| Cas | Résultat |
|---|---|
| `Format: =DateTimeFormat.LongDate` | `jeudi 12 novembre 2026` ; `Format: ="dd/mm/yyyy"` : `12/11/2026` |
| `IsEditable: =true`, saisie `vendredi 13 novembre 2026` + Entrée | acceptée : `SelectedDate` = 13 novembre 2026, `OnChange` +1 |
| saisie `13 novembre 2026` ou `14/11/2026` (ne suit pas le format) | le texte reste dans le champ, `SelectedDate` devient blank ➕ |
| `DefaultDate: =Blank()` | champ gris `31 décembre 2001` (texte d'invite), `SelectedDate` blank |
| ouverture du calendrier | volet à droite du sélecteur, 6 lignes de jours, boutons OK / Annuler ; mois et année cliquables |
| `StartYear` / `EndYear`, clavier, ouverture en bas d'écran | ⛔ non relevés |

## Lot 5 — `DataTable` (écran Screen26)

YAML : `DataTable@1.0.3` à 2 lignes `{a, b, c, dt: DateTime(2026,1,1,8,30,0), u: "https://example.com"}` et `DataTableColumn@1.0.1` : `A` (`Order: =2`), `B` (`Order: =1`), `C` (`Order: =3`), `DT` (`DateTime`, `Order` par défaut), `U` (`IsHyperlink: =true`, `OnSelect: =Set(nHL, nHL + 1)`) ; un `Label` `=Now()`. Lecture en aperçu Studio.

| Mesure | Valeur lue |
|---|---|
| Ordre rendu, colonnes déclarées A(2), B(1), C(3), DT(−1), U(−1) | `DT`, `U`, `B`, `A`, `C` : tri croissant d'`Order`, `−1` (défaut) en tête, égalités dans l'ordre du YAML ✅ |
| Date-heure en texte (`Text: =ThisItem.dt`, `DateTime(2026,1,1,8,30,0)`) | `1 janvier 2026 8:30` ; `DateTime(2026,2,3,14,5,9)` : `3 février 2026 14:05` (jour sans zéro, mois en lettres, heure sans zéro, sans secondes) |
| `Label` `=Now()` | `13 novembre 2026 18:07` (même format) |
| `IsHyperlink: =true` | texte bleu (couleur de lien), tronqué par `…` si la colonne est étroite |
| Clic sur une cellule `IsHyperlink` | `OnSelect` de la colonne appelé (+1) **et** la ligne devient sélectionnée ; aucun nouvel onglet |

## Lot 6 — `ModernDataGrid` (écrans Screen26, Screen27, Screen28)

YAML : `ModernDataGrid@1.0.0` (3 lignes `{n, t, b, u, e, p, c, d}`), `ModernDataGridColumn@1.0.0` par variante, `Items` changé par bouton (`Set(gTbl, …)`), lecteurs `CountRows(g.SelectedItems)`, `Concat(g.SelectedItems, t, ",")`, `g.Selected.t`, `IsBlank` / `IsEmpty`.

| Mesure | Valeur lue |
|---|---|
| Ordre des colonnes | **inverse** de l'ordre du YAML collé (`N, T, D, …` posé : `…, D, T, N` rendu) |
| Clic sur une ligne hors case | sélectionne la ligne (case cochée), `SelectedItems` = cette ligne |
| Clic sur une cellule `Button` | `OnSelect` de la colonne appelé ; ne sélectionne pas la ligne |
| Cases, ordre de `SelectedItems` | ordre des coches (lignes 3, 2, 1 cochées dans cet ordre : `t3,t2,t1`), comme le runtime ✅ |
| `Selected` en choix multiple | la dernière ligne cochée ✅ (`t1` après `t3,t2,t1` ; `y` après « tout » sur `z,y`) |
| `SelectedItems` au chargement | blank (`IsBlank` vrai, `IsEmpty` faux) |
| `SelectedItems` après décocher la dernière | table vide (`IsBlank` faux, `IsEmpty` vrai, `CountRows` 0) ; `Selected` blank |
| Case « tout » (500 lignes, ~3 visibles) | `CountRows(SelectedItems)` = 500 : toutes les lignes, pas seulement les chargées |
| `ShowSelector: =false` | pas de colonne de cases ✅ |
| `ShowHeaders: =false` | pas de ligne d'en-tête (cases présentes) ✅ |
| `Sortable: =false` | clic sur l'en-tête sans effet, pas d'indicateur de tri ✅ |
| `DisplayMode.Disabled` | cases et en-têtes grisés ; clic sur une ligne ou une case : aucune sélection ✅ |
| `Searchable: =true` | barre « Recherche de table » ; `T2` filtre les lignes contenant `t2` (insensible à la casse, toutes colonnes), annonce « Found 1 item » et « 1 élément(s) sélectionné(s) non affiché(s) » |
| `ShowAIRowSummary: =true` | aucun rendu ➕ |
| Tri : clic sur l'en-tête | croissant (flèche haut), 2e clic descendant (flèche bas), 3e clic : retour à l'ordre de `Items`, sans indicateur ; clic sur une autre colonne : tri croissant de celle-ci, l'indicateur précédent disparaît |
| Tri d'une colonne `Number` (9, 10, 2) | numérique : `2, 9, 10` |
| Tri d'une colonne `DateTime` | chronologique (croissant puis décroissant) |
| Tri d'une colonne `Currency` (`Text: =ThisItem.c`, 12.5, 7, 3.25) | **textuel** : `12.5, 3.25, 7` ; le texte passe de `12,5` (rendu initial) à `12.5` une fois trié ➕ |
| `Items` changé après un tri | le tri est gardé (descendant sur `D` appliqué aux nouvelles lignes) ✅ |

### Rendu des colonnes (sans, puis avec `FieldVariantName`)

Sans `FieldVariantName`, les colonnes `Boolean` et `Button` n'affichent rien (le bouton est un texte simple). Avec `FieldVariantName` :

| Variante | `FieldVariantName` | Rendu |
|---|---|---|
| `Boolean` | `"booleanColumn"` | `DisplayType` `Checkbox` : case cochée / décochée ; `Toggle` : interrupteur ; `Text` : `true` / `false` |
| `Button` | `"buttonColumn"` | petit bouton primaire (texte `Text`), `OnSelect` appelé au clic |
| `Image` | `"imageColumn"` | image 20×20 dans la cellule |
| `Email` | `"emailColumn"` | texte en couleur de lien |
| `Phone` | `"phoneColumn"` | texte en couleur de lien |
| `Url` | `"urlColumn"` | texte noir (pas de couleur de lien) |
| `Currency` | `"currencyColumn"` | nombre localisé (`12,5`), sans symbole monétaire |
| `ComplexOptionSet` | — | texte de `Text` |
| `Number` | `"numberColumn"` | nombre aligné |

## Lot 7 — `Classic/ComboBox` (écran Screen29)

YAML : `Items: =["p","q","r","s"]` **avec** `DisplayFields: =["Value"]` et `SearchFields: =["Value"]` ; sans ces deux propriétés la liste s'ouvre vide ➕. Lecteurs `Selected.Value`, `Concat(SelectedItems, Value, ",")`, `SearchText`.

| Cas | Résultat |
|---|---|
| `SelectMultiple: =false`, choix d'une ligne | la liste se ferme, le champ affiche le choix (pastille jaune, `×` quand il a le focus), `OnChange` +1 |
| `SelectMultiple: =false`, choix d'une autre ligne | remplace la précédente |
| `SelectMultiple: =false`, liste rouverte | le choix est mis en évidence, un champ de recherche (pointillé) est au-dessus des lignes |
| `SelectMultiple: =true`, clic sur une ligne | la liste **reste ouverte**, une pastille s'ajoute, `OnChange` +1 à chaque clic ; un second clic sur la ligne la retire |
| `SelectMultiple: =true`, `SelectedItems` | ordre des clics (`p,q,s,r` pour p, q, s, r cliqués dans cet ordre) |
| `SelectMultiple: =true`, `Selected` | la dernière ligne choisie (`r`) |
| `IsSearchable: =true` (défaut) | texte d'invite « Rechercher des éléments » ; la frappe filtre (le premier clic ouvre, un second place le focus dans le champ avant la frappe) |
| `SearchFields: =["City"]`, saisie `ly` | filtre `Beta` (Lyon) ; `YO` (majuscules) filtre aussi : insensible à la casse, sous-chaîne ; `Alp` (un `Name`) : liste vide, seuls les `SearchFields` comptent |
| `SearchText` lu après une frappe | la saisie (`ly`) ; le texte reste dans le champ après fermeture de la liste |
| `DisplayFields: =["Name","City"]` | la liste n'affiche que `Name` (1er champ) ➕ |
| `IsSearchable: =false` | pas de champ de recherche ni d'invite ; la liste s'ouvre avec la 1re ligne en évidence |
| `Items` vide | liste ouverte vide (champ de recherche seul) |
| `DisplayMode.View` | boîte blanche sans chevron ni invite |
| `DefaultSelectedItems: =["q"]` | `q` sélectionné au chargement (pastille) |

## Lot 8 — Clavier, curseur, années du sélecteur de date (écran Screen30)

Fixture : `Classic/CheckBox`, `Classic/Radio` (`x`, `y`, `z`), `Rating` (`Default: =2`), deux `Classic/Slider` (`Default` 0 et 30), `Classic/DatePicker` (`StartYear: =2025`, `EndYear: =2027`, `DefaultDate: =Date(2026,6,15)`), compteurs sur chaque événement. Touches envoyées par Chrome (événements clavier réels) après un clic de focus, lecture 1 s après.

| Mesure | Valeur lue |
|---|---|
| `CheckBox` : clic puis Espace | `OnSelect` 2, `OnCheck` 1, `OnUncheck` 1 : Espace inverse l'état et appelle `OnSelect` ✅ |
| `Radio` : flèche bas, flèche haut | la sélection suit (`x` → `y` → `x`), `OnChange` à chaque pas ✅ |
| `Radio` : flèche haut sur le premier, flèche bas sur le dernier | boucle : `x` → `z`, puis `z` → `x` ➕ |
| `Rating` (valeur 2) : flèche droite | `Value` 3, `OnChange` +1 ; deux flèches gauche : `Value` 1, `OnChange` +2 ✅ |
| `Rating` : clic sur l'étoile déjà choisie | pas de `OnChange` |
| `Slider` `OnChange` | une fois pour le curseur à `Default` 0 et deux fois pour celui à `Default: =30`, au **premier affichage de l'écran** (lu après la 1re navigation vers l'écran) ; un retour sur l'écran ne le redéclenche pas ✅ |
| `DatePicker` `StartYear` 2025 / `EndYear` 2027 | la liste des années du calendrier propose `2025`, `2026`, `2027` ✅ |
| `DatePicker` navigation de mois au-delà des bornes | butées : la flèche précédente est grisée et le calendrier reste sur janvier 2025 ; la flèche suivante est grisée et le calendrier reste sur décembre 2027 ✅ |
| `DatePicker`, liste d'années du calendrier | la souris ne la pilote pas (le clic traverse la liste et choisit un jour) ; le clavier oui (Bas, Bas, Entrée : 2025 → 2027) |
| `DatePicker`, hauteur du calendrier | le bas du volet est fixe : la flèche de mois monte ou descend avec le nombre de semaines du mois (4, 5 ou 6) |

## Lot 9 — Galeries, `FluidGrid`, `DataGrid` (écrans Screen31, Screen27)

| Mesure | Valeur lue |
|---|---|
| `Selected` après `Items` 50 → 40 (ligne 2 choisie par clic), **aperçu Studio** | `1` : retour à la 1re ligne |
| Même mesure, **player publié** (app « Relevés », publiée le 2026-11-13) | `1` : retour à la 1re ligne aussi (le moteur ne garde pas la position) ❌ |
| `Gallery` `BrowseLayout_Flexible_SocialFeed_ver5.0` collée (320×400) | `TemplateHeight` 340, `TemplateWidth` 312 |
| `Gallery` `BrowseLayout_Flexible_NewsFeed_ver5.0` collée (320×400) | `TemplateHeight` 220, `TemplateWidth` 320 |
| `FluidGrid` et `DataGrid` | non insérables depuis le volet Insérer (« grid » : aucun résultat, « grille » : « Conteneur de grille » seul) ; ils se collent en YAML (section suivante) |

### `FluidGrid` (Screen27, contrôle `fg`) : YAML relevé par « Copier »

```yaml
- fg:
    Control: FluidGrid@2.3.1
    Properties:
      Height: =150
      Width: =400
      X: =10
      Y: =10
    Children:
      - fgA:
          Control: DataCard@1.0.2
          Properties:
            Height: =60
            Width: =180
            X: =0
            Y: =0
      - DataCard1:                     # créé par « + Ajouter une section »
          Control: DataCard@1.0.2
          Variant: BlankCard
          Properties:
            Height: =100
            Width: =400
            X: =1
            Y: =0
```

- Studio : volet « Grille fluide », `Aligner sur les colonnes` activé, `Colonnes` 1, `Visible`, position, taille, `Couleur`, `Bordure` (2, noir par défaut, aucun relevé de valeur dans le YAML), `Accepte le focus` désactivé.
- Rendu dans Studio : cadre noir, chaque `DataCard` affiche « Ajouter un élément à partir du volet Insérer », un bouton « + Ajouter une section » sous les cartes.
- « + Ajouter une section » ajoute un `DataCard` `BlankCard` de 400×100 (`X: =1`, `Y: =0`) ; au volet Propriétés d'une carte : position `X`/`Y` (cases de grille), taille, `Couleur`, `Bordure`, `Mode d'affichage`, `Visible`, `Ajustement à la largeur` (désactivé).
- À l'aperçu, avec des `DataCard` vides : cadre noir sans contenu.

### `DataGrid` (Screen27, contrôle `dg`) : YAML relevé par « Copier »

```yaml
- dg:
    Control: DataGrid@2.2.0
    Properties:
      Height: =150
      Items: |+
        =Contacts
      Width: =400
      X: =430
      Y: =10
```

- Studio : volet « Table de données (mise hors service) » ; `Source de données` (grisée tant que `Items` n'est pas une table), `Affichages`, `Champs` (« 3 sélectionné(s) » après `Items: =Contacts`), texte d'absence de données (« Nous n'avons trouvé aucune donnée à afficher pour l'instant »), `Visible`, position, taille, `Couleur`, `Police`, taille 13, graisse, bordure 0, couleur et remplissage au pointage et à la sélection (jaune).
- Les colonnes choisies (ici `Full Name` et `Email`, sur `Contacts`) ne sont **pas** dans le YAML copié.
- Colonne (sélection dans Studio) : `Largeur` 240, `Auto extensible` actif, `Texte`, `Est un lien hypertexte` (désactivé).
- Sans source de données ni colonnes : texte « Aucun élément à afficher », `Selected` = 1re ligne.

## Annexe — états laissés dans l'app « Relevés »

- Écrans ajoutés : Screen22 à Screen31 (un par lot, voir les titres).
- `App.StartScreen` remis à `Screen8` ; la version publiée porte `Screen31`.
- Colonnes `ModernDataGrid` : voir lot 6 pour `FieldVariantName`.

## Lot 10 — Valeur invalide non vide d'un formulaire sur Dataverse (écran Screen32)

Fixture : `Form@2.4.4` `DataSource: =Contacts` (table Dataverse déjà dans l'app), cartes `TypedDataCard@1.0.7` : `lastname` (`ClassicTextualEdit`, `Required: =true`), `emailaddress1` (`ClassicTextualEdit`), `numberofchildren` (`ClassicNumberEdit`, `Update: =Value(dv.Text)`). Toutes les soumissions ont été faites avec un nom invalide ou refusé (aucun enregistrement créé).

| Saisie | Résultat |
|---|---|
| e-mail `abc` (carte texte, nom vide) | aucune erreur sur la carte e-mail ; seul `lastname` est signalé ➕ |
| `numberofchildren` = `abc` (nom vide) | aucune erreur sur la carte (la conversion échoue sans message), seul `lastname` est signalé |
| `numberofchildren` = `99999999999999` (nom `zz_releve`) | erreur de carte `La valeur doit être de 0 à 1000000000` ; `Form.Error` : `Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « numberofchildren ». Veuillez la corriger et réessayer.` ; aucun enregistrement créé ✅ |

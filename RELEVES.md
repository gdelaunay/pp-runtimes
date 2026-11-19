# Fiche de relevés — manques de parité restants

Mission : relever au player (et dans Studio quand c'est dit) **exactement** les valeurs listées ci-dessous, rien d'autre. Chaque relevé tranche une hypothèse du runtime. Pas de code, pas de proposition.

## Règles strictes

- **Ne relever que les cases du gabarit de rapport** (fin de fiche). Une valeur qui n'y a pas de case ne se relève pas, même si elle paraît intéressante.
- Pas d'inventaire de styles, pas de dump d'arbre DOM, pas de capture « pour info ». Une case = une valeur.
- Une case impossible à remplir : `⛔` et la raison en cinq mots. Ne jamais deviner ; persévérer dans Studio, mais ne pas y passer la session.
- Toujours au **player** (app publiée, `apps.powerapps.com/play/…`), sauf mention « Studio ».
- Couleurs en `rgb(r, g, b)` tel que `getComputedStyle` les rend ; tailles en px **locaux de l'app** (`offsetWidth`, `getComputedStyle`), jamais `getBoundingClientRect` (l'app est mise à l'échelle).
- Méthode d'accès, collage YAML, attache du player : [.releves/studio.md](.releves/studio.md) et [.releves/dom.md](.releves/dom.md).
- Survol et appui : événements souris *trusted* (`Input.dispatchMouseEvent` : `mouseMoved` pour le survol, `mousePressed` **sans** `mouseReleased` pour l'appui, lu puis relâché). Le CSS forcé ne marche pas.

## Conditions

- Environnement **gd-dev** (`https://dev-gd.crm12.dynamics.com`) pour tout, sauf la partie D (SharePoint, Excel) sur **GOULWEN-DEV** (`https://syd-sandbox-gd.crm12.dynamics.com`, solution `PPRuntimeTests` seulement ; liste `test_transformation_Voitures` du site SharepointSandbox-Goulwen : écriture autorisée).
- App canvas tablette 1366 × 768, **fr-FR** (navigateur et compte en français : vérifier qu'un `DatePicker` affiche « mars », pas « March »). Thème par défaut.
- Une app « Relevés parité » (gd-dev), un écran par partie (A, B, C…), nommé `scrA`, `scrB`… Partie D : une app sur GOULWEN-DEV.
- Rapport : `RAPPORT-RELEVES.md` à la racine, en recopiant **tel quel** le gabarit de la fin et en remplissant les cases.

## Hors fiche (arbitrés)

- Image externe en cours de téléchargement : écart assumé (le runtime ne publie que la mesure finale).
---

## A. Défauts de `Size` des modernes (écran `scrA`)

Hypothèse à trancher : la taille de police réelle de chaque contrôle **sans `Size` dans le YAML** (le catalogue annonce 24 ou 26, faux). Déjà relevés, ne pas refaire : `ModernButton` 14, `ModernLink` 15.

Coller ce YAML (deux collages de 5), **sans aucune propriété `Size`** :

```yaml
- a1:
    Control: ModernTextInput
    Properties: {Value: ="Texte", X: =20, Y: =20}
- a2:
    Control: ModernNumberInput
    Properties: {Value: =5, X: =20, Y: =80}
- a3:
    Control: ModernDropdown
    Properties: {Items: =["Un", "Deux"], X: =20, Y: =140}
- a4:
    Control: ModernCombobox
    Properties: {Items: =["Un", "Deux"], X: =20, Y: =200}
- a5:
    Control: ModernDatePicker
    Properties: {SelectedDate: =Date(2025, 3, 15), X: =20, Y: =260}
```

```yaml
- a6:
    Control: ModernCheckbox
    Properties: {Label: ="Case", X: =400, Y: =20}
- a7:
    Control: ModernToggle
    Properties: {Label: ="Bascule", X: =400, Y: =80}
- a8:
    Control: ModernRadio
    Properties: {Items: =["Un", "Deux"], X: =400, Y: =140}
- a9:
    Control: ModernText
    Properties: {Text: ="Texte", X: =400, Y: =260}
- a10:
    Control: ModernTabList
    Properties: {Items: =["Un", "Deux"], X: =400, Y: =320}
```

Si Studio refuse une propriété du YAML (nom faux) : la retirer, garder le contrôle, le noter dans la case « remarque ».

À relever, par contrôle, **deux valeurs seulement** :
1. `Self.Size` lu dans Studio (sélectionner le contrôle, propriété `Size` du panneau : valeur affichée, ou « vide »).
2. `font-size` calculé (`getComputedStyle`) **du nœud qui porte le texte** : la valeur saisie (a1, a2), le texte choisi ou l'invite (a3, a4), la date (a5), le libellé (a6, a7, première option a8, a9, premier onglet a10).

Ne pas relever : hauteur, police, couleur, padding, autres nœuds.

## B. Rendus supposés (écran `scrB`)

### B1. `Header` : couleurs de `Style`

```yaml
- b1:
    Control: Header
    Properties: {Style: ="Light", X: =0, Y: =0, Width: =683}
- b2:
    Control: Header
    Properties: {Style: ="Neutral", X: =0, Y: =100, Width: =683}
```

Si `Style` attend un enum (`HeaderStyle.Light`…), utiliser l'enum. Hypothèse : Light = fond `rgb(255, 255, 255)`, texte `rgb(36, 36, 36)` ; Neutral = fond `rgb(245, 245, 245)`, texte `rgb(36, 36, 36)`.

À relever, pour b1 et b2 : `background-color` de la barre, `color` du titre. Rien d'autre.

### B2. `Toolbar` : `Padding` et police

```yaml
- b3:
    Control: Toolbar
    Properties: {Padding: ="Small", X: =0, Y: =200, Width: =600}
- b4:
    Control: Toolbar
    Properties: {Padding: ="Large", X: =0, Y: =260, Width: =600}
- b5:
    Control: Toolbar
    Properties: {FontSize: =18, FontWeight: =FontWeight.Bold, FontItalic: =true, X: =0, Y: =320, Width: =600}
```

(`Padding` : prendre la forme acceptée par Studio, texte ou enum.) Hypothèse : padding de la barre Small `0px 4px`, défaut Medium `4px 8px`, Large `4px 20px` ; b5 : les boutons à 18px, gras 700, italique.

À relever : `padding` calculé de l'élément `role="toolbar"` (b3, b4, et une Toolbar par défaut si elle existe déjà, sinon `⛔`) ; pour b5, sur le **libellé du premier bouton** : `font-size`, `font-weight`, `font-style`.

### B3. `ModernDataGrid` : date-heure en français

```yaml
- b6:
    Control: ModernDataGrid
    Properties:
      Items: =Table({d: DateTime(2026, 1, 1, 8, 30, 0)})
      X: =0
      Y: =400
```

Ajouter une colonne `dateTimeColumn` sur `d` depuis Studio (comme au relevé précédent : volet Champs ; si impossible, `⛔`). Hypothèse : « 1 janvier 2026 08:30 ».

À relever : le texte exact de la cellule (copier-coller, espaces compris).

### B4. `ModernDatePicker` : noms accessibles

```yaml
- b7:
    Control: ModernDatePicker
    Properties: {Placeholder: ="Choisir", X: =700, Y: =20}
- b8:
    Control: ModernDatePicker
    Properties: {SelectedDate: =Date(2025, 3, 15), Placeholder: ="Choisir", X: =700, Y: =80}
```

Hypothèse (relevé précédent, en anglais) : champ `combobox` nommé par le placeholder même avec une date ; bouton calendrier nommé par la date (« 15 mars 2025 ») ou par le placeholder.

À relever, pour b7 et b8 : nom accessible (arbre d'accessibilité CDP, champ `name`) du champ et du bouton calendrier. Quatre valeurs.

## C. Interactions supposées (écran `scrC`)

### C1. `Classic/ComboBox` : survol et appui des lignes du volet

```yaml
- c1:
    Control: Classic/ComboBox
    Properties: {Items: =["Un", "Deux", "Trois"], DisplayFields: =["Value"], SearchFields: =["Value"], X: =20, Y: =20}
```

Ouvrir le volet. Hypothèse : survol et appui d'une ligne non choisie = `HoverFill`/`PressedFill` du contrôle.

À relever, sur la ligne « Deux » (non choisie) : `background-color` et `color` au repos, au survol, à l'appui. Puis les valeurs de `c1.HoverFill` et `c1.PressedFill` (panneau Studio). Huit valeurs.

### C2. `Attachments` : focus de « Joindre un fichier »

Écran `scrPJ` de l'app « Relevés » (gd-dev) : formulaire `frmPJ` sur « Projets pp » avec sa carte Attachments (`DataCardValue4`), déjà publié (mettre `Item` sur une ligne existante). Donner le focus à « Joindre un fichier » au clavier (Tab).

Hypothèse : fond `ItemFill`, pointillé 1px `ItemColor`, bordure du contrôle épaissie à `FocusedBorderThickness`.

À relever : `background-color`, `outline` (ou `border`) du lien « Joindre un fichier » au focus ; `border-width` du contrôle au focus ; valeurs de `ItemFill`, `ItemColor`, `FocusedBorderThickness` (panneau). Six valeurs.

### C3. `AddMedia` : ajustement de l'image

```yaml
- c2:
    Control: AddMedia
    Properties: {X: =400, Y: =20, Width: =300, Height: =150}
```

Y déposer une image **plus haute que large** (demander à l'utilisateur un fichier, ou en créer une de 100 × 400). Hypothèse : image contenue (`contain`), centrée.

À relever : `object-fit` (ou `background-size`) et position de l'image affichée ; largeur et hauteur rendues de l'image. Quatre valeurs.

### C4. Galerie `ShowNavigation`

```yaml
- c3:
    Control: Gallery
    Variant: BrowseLayout_Horizontal_TwoTextOneImageVariant_ver5.0
    Properties: {Items: =Sequence(20), ShowNavigation: =true, X: =0, Y: =250, Width: =600, Height: =200}
```

(Variante : prendre une galerie horizontale proposée par Studio si ce nom est refusé.) Hypothèse : bouton « › » gris à droite, centré en hauteur.

À relever, pour le bouton « suivant » (puis « précédent » après un clic sur suivant) : largeur, hauteur, `left`/`right` et `top` dans la galerie, `background-color`, `color` de la flèche, nom accessible. Quatorze valeurs au plus.

### C5. `DataTable` : `AutoWidth` d'une colonne qui n'est pas la dernière

```yaml
- c4:
    Control: DataTable
    Properties: {Items: =Table({a: "x", b: "y", c: "z"}), X: =700, Y: =250, Width: =600}
```

Ajouter les colonnes a, b, c (volet Champs). Mettre `AutoWidth` vrai sur **a** seulement, `Width` 100 sur b et c (`AutoWidth` faux). Hypothèse : sans effet, la dernière colonne (c) prend le reste.

À relever : largeur rendue (`offsetWidth`) de a, b, c. Trois valeurs.

## D. Données (app sur GOULWEN-DEV)

### D1. Pagination SQL Server et Excel

Si une table SQL Server et un tableau Excel d'au moins 150 lignes existent déjà dans `PPRuntimeTests`, sinon `⛔` (ne rien créer). Galerie sur chacun, Monitor ouvert, défiler jusqu'en bas.

Hypothèse : `$top=100` puis `@odata.nextLink`.

À relever, par source : l'URL de la première requête de données (paramètres `$top`/`$skip`…), le nom du paramètre de la page suivante, le nombre de lignes de la 1re réponse. Six valeurs.

### D2. SharePoint `test_transformation_Voitures`

Formules en boutons, résultat lu par `Copy(JSON(…))` :

| Cas | Formule |
|---|---|
| pièces | `JSON(First(test_transformation_Voitures).Attachments)` (si la colonne existe) et le type affiché par Studio au survol de `Attachments` |
| choix | `JSON(Choices(test_transformation_Voitures.<colonne choix>))` |
| personne | `Patch(test_transformation_Voitures, First(…), {<colonne personne>: {Claims: "i:0#.f|membership|nexiste@pas.fr", DisplayName: "X"}})` puis `Errors(test_transformation_Voitures)` |
| image | `Patch(test_transformation_Voitures, First(…), {<colonne image>: "https://exemple.invalide/x.png"})` puis `Errors(…)` |

Noms de colonnes : les lire dans Studio, les noter. Remettre ensuite la ligne modifiée dans son état (noter l'avant).

Puis l'écriture des pièces (lot 2 des pièces jointes) : formulaire d'édition sur la liste (`Item` : un élément de test créé pour l'occasion, noter son `ID`), carte Attachments ajoutée par « Modifier les champs ». Joindre un fichier (le demander à l'utilisateur si l'outil échoue), retirer une pièce existante, « Envoyer » (`SubmitForm`). Monitor ouvert : relever les requêtes du connecteur à l'envoi (méthode et chemin, sans le contenu en base64), puis le `JSON(….Attachments)` de l'élément après rechargement du player. Supprimer l'élément de test à la fin.

À relever : le JSON ou le message d'erreur exact de chaque cas, et pour « pièces » le type Studio ; pour l'écriture, les requêtes d'ajout et de retrait et le JSON relu. Huit valeurs.

### D3. Messages de la source

| Cas | Formule (bouton, puis `Copy(JSON(FirstError.Message))` ou la notification) | Où |
|---|---|---|
| plage | `Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "R-plage", pptst_priorite: 99})` | gd-dev (Dataverse, plage 0 à 20) |
| date Excel | `First(<tableau Excel avec une cellule date en texte>).<colonne date>` | GOULWEN-DEV, seulement si un tel classeur existe, sinon `⛔` |

À relever : le message exact (notification et `FirstError.Message`). Supprimer la ligne « R-plage » si elle a été créée. Trois valeurs.

---

## Gabarit du rapport (`RAPPORT-RELEVES.md`)

Recopier tel quel, remplir les cases vides. Ajouter seulement une colonne « remarque » courte si nécessaire, et en annexe le YAML de chaque écran (« Afficher code »).

```markdown
# Rapport de relevés — parité

Date : · Environnements : · Navigateur/langue : · App(s) :

## A. Size des modernes

| Contrôle | `Size` (Studio) | `font-size` du texte | Remarque |
|---|---|---|---|
| a1 ModernTextInput | | | |
| a2 ModernNumberInput | | | |
| a3 ModernDropdown | | | |
| a4 ModernCombobox | | | |
| a5 ModernDatePicker | | | |
| a6 ModernCheckbox | | | |
| a7 ModernToggle | | | |
| a8 ModernRadio | | | |
| a9 ModernText | | | |
| a10 ModernTabList | | | |

## B1. Header

| Style | fond de la barre | couleur du titre | Verdict |
|---|---|---|---|
| Light | | | |
| Neutral | | | |

## B2. Toolbar

| Cas | Valeur | Verdict |
|---|---|---|
| padding Small | | |
| padding Medium (défaut) | | |
| padding Large | | |
| b5 font-size / font-weight / font-style | | |

## B3. ModernDataGrid date-heure

| Texte de la cellule | Verdict |
|---|---|
| | |

## B4. ModernDatePicker noms accessibles

| Contrôle | nom du champ | nom du bouton calendrier | Verdict |
|---|---|---|---|
| b7 (sans date) | | | |
| b8 (15/03/2025) | | | |

## C1. ComboBox, ligne « Deux »

| État | background-color | color |
|---|---|---|
| repos | | |
| survol | | |
| appui | | |

`HoverFill` = · `PressedFill` = · Verdict :

## C2. Attachments, focus

| Valeur | Relevé |
|---|---|
| fond du lien au focus | |
| outline/bordure du lien au focus | |
| border-width du contrôle au focus | |
| ItemFill | |
| ItemColor | |
| FocusedBorderThickness | |

Verdict :

## C3. AddMedia

| object-fit / background-size | position | largeur rendue | hauteur rendue | Verdict |
|---|---|---|---|---|
| | | | | |

## C4. ShowNavigation

| Bouton | largeur | hauteur | left/right | top | fond | flèche | nom accessible |
|---|---|---|---|---|---|---|---|
| suivant | | | | | | | |
| précédent | | | | | | | |

## C5. DataTable AutoWidth

| a (AutoWidth) | b (100) | c (100) | Verdict |
|---|---|---|---|
| | | | |

## D1. Pagination

| Source | 1re requête | paramètre page suivante | lignes 1re réponse |
|---|---|---|---|
| SQL Server | | | |
| Excel | | | |

## D2. SharePoint

| Cas | Résultat exact |
|---|---|
| pièces (JSON) | |
| pièces (type Studio) | |
| choix | |
| personne invalide | |
| image invalide | |
| écriture : requête d'ajout | |
| écriture : requête de retrait | |
| écriture : JSON relu | |

## D3. Messages

| Cas | Message exact |
|---|---|
| plage (notification) | |
| plage (FirstError.Message) | |
| date Excel illisible | |

## Annexe : YAML des écrans
```

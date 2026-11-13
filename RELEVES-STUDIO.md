# Relevés Power Apps Studio

Fichier en cours de consommation : une section traitée est documentée dans `canvas/docs/support.md` (comportement + limites) puis effacée d'ici ; ce qui reste est la spec des items à venir.

- **Date** : 2026-11-12
- **Environnement** : gd-dev « Développement » (`https://dev-gd.crm12.dynamics.com`)
- **App** : « Relevés » (canvas, tablette 1366×768, fr-FR), un écran par lot ; « Contrôles et thèmes modernes » désactivé (Paramètres → Mises à jour), sauf mention contraire
- **Lecture** : bouton `Copy(JSON(…))` en aperçu Studio, puis lecture du presse-papiers ; YAML lu par clic droit sur l'écran → Copier
- **Collage** : YAML écrit dans le presse-papiers, puis clic droit sur le canevas, Échap, clic, `Ctrl+V`

Verdicts : ✅ confirmée · ❌ contredite · ➕ comportement nouveau · ⛔ non relevé

## Gallery

Écran `Screen10`, aperçu Studio. Look, rôles ARIA et hauteur rendue des lignes : [RELEVES-DOM.md](RELEVES-DOM.md).

### Défauts

**Insertion par le menu** (`Gallery@2.15.0`), YAML écrit :

| Menu | `Variant` | Propriétés de la galerie écrites | Modèle |
|---|---|---|---|
| Galerie verticale | `BrowseLayout_Vertical_TwoTextOneImageVariant_ver5.0` | `BorderColor`, `X`, `Y` | `Image1`, `Title1`, `Subtitle1`, `NextArrow1` (`Icon.ChevronRight`), `Separator1`, `Rectangle1` (barre de sélection, `Visible: =ThisItem.IsSelected`) |
| Galerie horizontale | `BrowseLayout_Horizontal_TwoTextOneImageVariant_ver5.0` | `BorderColor`, `X`, `Y` | `Image2`, `Title2`, `Subtitle2` |
| Galerie à hauteur flexible | `BrowseLayout_Flexible_SocialFeed_ver5.0` | `BorderColor`, `X`, `Y` | `ProfileImage1`, `Title3`, `Image3`, `Body1` (`AutoHeight: =true`) |

`Items` vaut `CustomGallerySample` (barre de formule). Volet Propriétés de la galerie verticale insérée :

| Propriété (volet) | Valeur |
|---|---|
| Taille | 640 × 575 |
| Nombre d'éléments par ligne (`WrapCount`) | 1 |
| Taille du modèle (`TemplateSize`) | 104 |
| Marge intérieure du modèle (`TemplatePadding`) | 0 |
| Afficher la barre de défilement (`ShowScrollbar`) | activé |
| Afficher la navigation (`ShowNavigation`) | désactivé |
| Étape de navigation (`NavigationStep`) | 1 |
| Transition | Aucun |

Les contrôles du modèle inséré portent `OnSelect: =Select(Parent)` et `FontWeight: =If(ThisItem.IsSelected, FontWeight.Semibold, FontWeight.Normal)` ; le YAML complet est en annexe.

**Galeries collées sans ces propriétés** (`Variant: Vertical` 300×400, `Horizontal` 400×190, `BrowseLayout_Flexible_SocialFeed_ver5.0` 320×400), lues par un label par propriété (`"nom=" & <propriété>`) :

| Propriété | Verticale | Horizontale | Flexible |
|---|---|---|---|
| `TemplatePadding` | **5** | **5** | — |
| `TemplateHeight` | **280** | 180 (= 190 − 2×5) | **340** |
| `TemplateWidth` | 290 (= 300 − 2×5) | **320** | — |
| `TemplateSize`, `ShowScrollbar`, `ShowNavigation`, `NavigationStep`, `Transition`, `WrapCount` | ➕ **illisibles en formule** : le label qui les lit reste vide (erreur), pour les trois variantes | | |

### Hauteur variable

Galerie `galF` (flexible), `Items: =AddColumns(Sequence(4), txt, Concat(Sequence(Value * 12), "mot ", ""))`. Dans le modèle : `lblF` (`AutoHeight: =true`, `Width: =280`) et `btnF` (`Y: =lblF.Y + lblF.Height`), dont l'`OnSelect` collecte `lblF.Height`, `Parent.TemplateHeight` et `Self.Y`.

| Ligne | Mots | `lblF.Height` | `Parent.TemplateHeight` | `btnF.Y` | Écart vertical rendu jusqu'à la ligne suivante (capture, px d'app) |
|---|---|---|---|---|---|
| 1 | 12 | 52 | 340 | 52 | ≈ 122 |
| 2 | 24 | 93 | 340 | 93 | ≈ 163 |
| 3 | 36 | 135 | 340 | 135 | — |

✅ La ligne prend la hauteur de son contenu (`AutoHeight` du label). `TemplateHeight` reste la valeur nominale (340) pour chaque ligne. Le rendu dépasse le bas du contenu (label + bouton de 24) d'environ 46 px : mesure exacte dans le DOM.

### Sélection

`galA` : `Items: =AddColumns(Sequence(Coalesce(gN, 50)), t, "Ligne " & Value)`, `OnSelect: =Collect(colEv, {s: "gal", v: galA.Selected.Value})`. Dans le modèle, un label `lblA` (sans `OnSelect`) et un bouton `btnA` (`OnSelect: =Collect(colEv, {s: "child", v: ThisItem.Value, sel: galA.Selected.Value})`).

| Action | `galA.Selected.Value` | Évènements collectés |
|---|---|---|
| Chargement | **1** (`IsBlank(Selected)` false) | — |
| Clic sur le label de la ligne 2 | 2 | **aucun** : l'`OnSelect` de la galerie ne part pas |
| Clic sur le bouton de la ligne 1 | 1 | `child:1/1` : l'`OnSelect` de l'enfant tourne avec `Selected` **déjà** sur sa ligne ; celui de la galerie ne part pas |
| Clic sur une zone vide de la ligne 2 | 2 | `gal:2` |
| `Items` 50 → 40 (ligne 2 sélectionnée, toujours présente) | **1** | — |
| Ligne 3 sélectionnée, `Items` 50 → 40 | **1** | — |
| Clic sur le bouton d'une ligne de la galerie flexible (ligne 3) | `galF.Selected.Value` = 3 | — |

`Default` : `galB` (`Default: =First(Filter(AddColumns(Sequence(50), t, "Ligne " & Value), Value = 5))`) donne `Selected.Value` = **5** au chargement et s'affiche **défilée jusqu'à la ligne 5** (`VisibleIndex` 5).

### Défilement, `AllItems`, `AllItemsCount`, `VisibleIndex`

| État | `AllItemsCount` | `CountRows(AllItems)` | `VisibleIndex` |
|---|---|---|---|
| Chargement, 50 lignes | 50 | 50 | 1 |
| Après 5 crans de molette (lignes 3 et 4 visibles, la 2 coupée en haut) | 10 (`Items` passés à 10) | — | **2** |
| `Items` 10 → 50 après ce défilement | 50 | — | **2** : ➕ la position de défilement est **conservée**, pas de retour en haut |
| `Items` 50 → 40 | 40 | — | 2 |

- `VisibleIndex` = index de la première ligne au moins partiellement visible.
- Le défilement ne change pas `Selected`.

`CountRows('Essais pp')`, `CountRows(Contacts)`, `CountRows('Projets pp')`, `CountRows('Tâches pp')` lus dans un bouton de cet écran : **0** pour les quatre. Refait dans `Screen20` (aperçu) avec une ligne `RS-cnt` créée puis supprimée : `CountRows('Tâches pp')` reste **0** alors que `CountRows(Filter('Tâches pp', StartsWith(Titre, "RS-cnt")))` donne **1** après création (0 avant et après suppression). Monitor : `CountRows('Tâches pp')` envoie `GET …/api/data/v9.0/RetrieveTotalRecordCount(EntityNames=["pptst_pptache"])` (opération `getScalarResult`) et la réponse est `EntityRecordCountCollection.Values: [0]` alors que la ligne existe ; le `CountRows(Filter(…))` part dans une 2e requête `getScalarResult`. Microsoft Learn : `RetrieveTotalRecordCount` renvoie un instantané de moins de 24 h, et `CountRows(<source>)` sans filtre sur Dataverse lit ce compteur en cache, donc pas exact ; contournement `CountIf(<source>, True)`. ✅ cause établie.

### Verdicts

| Mesure | Verdict |
|---|---|
| Défauts | ➕ voir tables ; insérée : `TemplateSize` 104, `TemplatePadding` 0, `WrapCount` 1, barre de défilement oui, navigation non, `NavigationStep` 1, Transition Aucun ; collée : `TemplatePadding` 5 |
| `TemplateSize`, `ShowScrollbar`, `ShowNavigation`, `NavigationStep`, `Transition`, `WrapCount` lus en formule | ➕ impossible (erreur) |
| `Selected` au chargement | ✅ 1re ligne |
| `Selected` après clic | ✅ ligne cliquée, avant l'`OnSelect` d'un enfant |
| `Selected` après changement d'`Items` | ➕ revient à la 1re ligne, même si la ligne sélectionnée existe encore |
| `Default` | ✅ sélectionne et fait défiler jusqu'à la ligne |
| `OnSelect` galerie vs enfant | ➕ clic sur un enfant qui a un `OnSelect` (ou sur un label sans `OnSelect`) : seul l'enfant ; clic sur une zone vide : la galerie |
| Remise en haut au changement d'`Items` | ❌ non, le défilement est conservé |
| `AllItemsCount`, `VisibleIndex` | ✅ voir table |
| Chargement de la page suivante (100 lignes) | ✅ Dataverse et SharePoint : comportement dans `canvas/docs/support.md` § Galeries |
| Accessibilité | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## Form / DataCard

Écran `Screen11`, aperçu Studio. Source `Tâches pp`.

Formulaire inséré par le menu « Formulaire de modification ». Ensuite :

- `DataSource: ='Tâches pp'` saisi dans la barre de formule ;
- champs Projet, Version Number et Titre ajoutés par « Modifier les champs » ;
- YAML copié puis recollé avec `Item: =gItem`, `OnSuccess`, `OnFailure` et `OnReset`, chacun de forme `Collect(colFs, {e: …, mode: Text(Form1.Mode), ls: …})`.

Lecture par un label par propriété, en capture.

### Disposition et cartes générées

YAML écrit par Studio (`Form@2.4.4`, `Variant: Classic`, `Layout: Vertical`) : le formulaire n’écrit que `BorderColor`, `DataSource`, `X`, `Y`. Cartes `TypedDataCard@1.0.7`, `IsLocked: true` :

| Carte | `Variant` | `DataField` | `Default` | `Required` | `Update` | `Width` | `X` / `Y` (YAML) |
|---|---|---|---|---|---|---|---|
| `Projet_DataCard1` | `ClassicComboBoxEdit` | `"pptst_Projet"` | `ThisItem.Projet` | false | `DataCardValue1.Selected` | 266 | 0 / 0 |
| `Version Number_DataCard1` | `ClassicTextualView` | `"versionnumber"` | `ThisItem.'Version Number'` | false | — | 266 | 1 / 0 |
| `Titre_DataCard1` | `ClassicTextualEdit` | `"pptst_titre"` | `ThisItem.Titre` | **true** | `DataCardValue3.Text` | 266 | 2 / 0 |

`DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,<colonne>)`. Titre a en plus `MaxLength: =DataSourceInfo([@'Tâches pp'], DataSourceInfo.MaxLength, pptst_titre)`.

Contrôles d'une carte (`MetadataKey`) :

| Contrôle | `MetadataKey` | Propriétés notables |
|---|---|---|
| `DataCardKey` (`Label`) | `FieldName` | `Text: =Parent.DisplayName`, `AutoHeight: =true`, `Height: =34`, `Wrap: =false`, `X: =30`, `Y: =10`, `Width: =Parent.Width - 60` |
| `DataCardValue` | `FieldValue` | Edit texte : `Classic/TextInput`, `Default: =Parent.Default`, `DelayOutput: =true`, `DisplayMode: =Parent.DisplayMode`, `MaxLength: =Parent.MaxLength`, `BorderColor: =If(IsBlank(Parent.Error), Parent.BorderColor, Color.Red)`, `Y: =DataCardKey.Y + DataCardKey.Height + 5`. Edit lookup : `Classic/ComboBox`, `Items: =Choices([@'Tâches pp'].pptst_Projet)`, `DefaultSelectedItems: =Parent.Default`, `SelectMultiple: =false`. Vue : `Label`, `Text: =Parent.Default`, `AutoHeight: =true` |
| `ErrorMessage` (`Label`) | `ErrorMessage` | `Text: =Parent.Error`, `Visible: =Parent.DisplayMode=DisplayMode.Edit`, `Live: =Live.Assertive`, `AutoHeight: =true`, `Height: =10`, `Size: =14`, `FontWeight.Semibold`, couleur `RGBA(168, 0, 0, 1)`, `Y: =DataCardValue.Y + DataCardValue.Height` |
| `StarVisible` (`Label`) | `FieldRequired` | `Text: ="*"`, `Visible: =And(Parent.Required, Parent.DisplayMode=DisplayMode.Edit)`, `Width: =30`, `Align.Center`, `Y: =DataCardKey.Y` |

Les cartes en vue (Version Number) n'ont ni `ErrorMessage` ni `StarVisible`. YAML complet en annexe.

Valeurs lues (formulaire 800 × 500 par défaut) :

| Mesure | Valeur |
|---|---|
| `Form1.Width` / `Height` | 800 / 500 |
| `Form1.Columns` | ➕ illisible en formule (label en erreur) |
| Cartes `X,Y,Width,Height` lues en formule (mode Edit avec `Item`) | 0,0,266,99 ; **266**,0,266,99 ; **532**,0,266,99 : `X` du YAML = index de colonne, `X` lu = pixels ; 3 colonnes de 266 |
| Hauteur de la carte Titre pendant la saisie qui suit l'erreur | 112, puis 99 après la soumission réussie |
| Sans `Item` (mode Edit, `Item` blank) | le formulaire affiche « Aucun élément à afficher » ; cartes `X,Y,Width,Height` blank |

### Modes

| Action | `Text(Form1.Mode)` | `Text(Form1.DisplayMode)` | `Valid` | `Unsaved` | Rendu |
|---|---|---|---|---|---|
| Chargement, `Item` blank | 0 | edit | false | false | « Aucun élément à afficher » |
| `Set(gItem, First('Tâches pp'))` | 0 | edit | true | false | 3 cartes ; Titre = « Cadrage : rel_001 » dans une zone de saisie ; Version Number = 5545252 ; liste Projet vide ; étoile devant Titre |
| `ViewForm(Form1)` | **2** | **view** | true | false | plus d'étoile ; Titre et Projet affichés dans des zones blanches sans bordure |
| `NewForm(Form1)` | **1** | edit | **false** (Titre requis vide) | false | champs vides, Version Number vide, étoile |

En View, les propriétés lues de l'extérieur restent celles du mode Edit : `Titre_DataCard1.DisplayMode` = edit, `StarVisible2.Visible` = true, `DataCardValue3.DisplayMode` = edit, alors que l'étoile n'est plus à l'écran (relu après 6 s).

### Soumission et validation

| Étape | `Mode` | `Valid` | `Unsaved` | `Error` / `ErrorKind` | `LastSubmit.Titre` | `Updates.Titre` | Évènements |
|---|---|---|---|---|---|---|---|
| `NewForm`, `SubmitForm` à vide | 1 | false | false | « Une entrée est obligatoire ou la valeur d'une entrée n'est pas valide. Champ(s) présentant des problèmes : « Titre ». Veuillez la corriger et réessayer. » / **11** | blank | blank | `OnFailure` (`Form1.Error` = ce texte) |
| saisie « RS-form » dans Titre, Tab | 1 | true | **true** | inchangé : l'erreur précédente reste | blank | RS-form | — |
| `SubmitForm` | **0** | true | false | blank / 0 | **RS-form** | `Cadrage : rel_001` (l'`Item` réaffiché) | `OnSuccess`, avec `Text(Form1.Mode)` = **0** |
| saisie « modif », Tab | 0 | true | true | blank | RS-form | modif | — |
| `ResetForm(Form1)` | 0 | true | **false** | blank | **blank** | Cadrage : rel_001 | `OnReset` |

Rendu de l'échec de validation (capture) :

- bandeau d'erreur en haut de l'app avec le texte de `Form1.Error` ; il reste affiché après la soumission réussie, jusqu'à fermeture manuelle ;
- sous le champ : « Titre est obligatoire. » en rouge gras (`Titre_DataCard1.Error` = `ErrorMessage2.Text`) ;
- bordure de la zone de saisie en rouge.

`ErrorKind` 11 : valeur numérique de `Text(Form1.ErrorKind)` ; une ligne « RS-form » a été créée dans `Tâches pp`.

### Verdicts

| Mesure | Verdict |
|---|---|
| Disposition | ➕ `X` d'une carte : index de colonne dans le YAML, pixels en formule ; 3 colonnes par défaut sur 800 ; `Columns` illisible ; `Layout: Vertical` est un attribut YAML du formulaire, pas une propriété |
| Défauts d'une carte générée | ✅ voir tables (`DataCardKey`, `DataCardValue`, `ErrorMessage`, `StarVisible`) |
| `FormMode` | ✅ Edit 0, New 1, View 2 ; ➕ en View, les propriétés des cartes lues de l'extérieur restent celles d'Edit |
| `SubmitForm` | ✅ `OnSuccess`/`OnFailure` ; ➕ après un `NewForm` soumis, le mode repasse à Edit dès `OnSuccess` et le formulaire réaffiche son `Item`, pas la ligne créée |
| `Unsaved` | ✅ true dès qu'un champ change, false après soumission ou reset |
| `Error` | ➕ garde le message d'échec jusqu'à la soumission suivante, même une fois le champ corrigé |
| `ResetForm` | ✅ valeurs rétablies, `OnReset`, ➕ `LastSubmit` vidé |
| Validation d'un champ requis | ✅ message « <Nom> est obligatoire. », bordure rouge, bandeau global |
| `Layout` horizontal, `NumberOfColumns`, largeur d'un formulaire | ✅ voir « Formulaire : `Layout` et `NumberOfColumns` » ; ➕ `WidthFit` absent du catalogue de `Form` |
| FluidGrid | ⛔ pas de propriété ni de variante de ce nom dans le catalogue (`Variant` : `Classic`, `Modern`) ; non posé |
| Look des cartes, focus, `aria` | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## Classiques restants

Écran `Screen12`, aperçu Studio, thème moderne `OrLibre` (Primary `#796618`).

Contrôles collés **sans** propriétés de style ni de taille, seulement `X`, `Y`, `Items` le cas échéant et un compteur par évènement (`OnChange: =Set(nXX, nXX + 1)`, `OnCheck`, `OnUncheck`, `OnTimerStart`, `OnTimerEnd`). Un label par contrôle lit ses sorties. Les propriétés lues sont celles que le catalogue (`canvas/reference/controls.json`) déclare en sortie.

- `Classic/CheckBox` n'a **pas** d'`OnChange` : le collage échoue avec `PA2108 : Unknown property 'OnChange' for control type 'Classic/CheckBox'`.
- `Default`, `AllowEmptySelection`, `DefaultDate`, `StartYear`, `EndYear`, `IsSearchable`, `ReadOnly` ne sont pas des sorties.
- `SelectMultiple` n'est une sortie que de `ListBox`.

Look, états et accessibilité : [RELEVES-DOM.md](RELEVES-DOM.md).

### Défauts (chargement)

| Contrôle | YAML posé | Valeurs lues |
|---|---|---|
| `Classic/DropDown` | `Items: =["a", "b", "c"]` | `Selected.Value` **a** (1re ligne), `SelectedText.Value` a, 328×40, `Size` 13 |
| `Classic/CheckBox` | — | `Value` false, `Text` **« Option »**, 150×50, `CheckboxSize` 40, `Size` 13 |
| `Classic/Toggle` | — | `Value` false, `TrueText` **« Activée »**, `FalseText` **« Désactivée »**, `ShowLabel` true, 92×28 ; à l'écran, le libellé est rogné (« tivée ») |
| `Classic/Radio` | `Items: =["x", "y", "z"]` | `Selected` **blank**, `Default` blank, `Layout` vertical, `RadioSize` 40, 160×100, `Size` 13 ; la 3e option est coupée par la hauteur |
| `Classic/Slider` | — | `Value` 50, `Min` 0, `Max` 100, `Layout` horizontal, `ShowValue` true, 320×40 ; ➕ **`OnChange` déclenché une fois au chargement** |
| `Classic/DatePicker` | — | `SelectedDate` = date du jour (affichée « 12 novembre 2026 »), `Format` `'shortdate'`, `IsEditable` false, 328×40 |
| `Classic/ComboBox` | `Items: =["p", "q", "r"]` | `Selected` blank, `CountRows(SelectedItems)` blank au chargement, 328×40 ; texte d'invite « Rechercher des éléments » |
| `Rating` | — | `Value` **3**, `Default` 3, `Max` 5, 200×40 |
| `ListBox` | `Items: =["l1", "l2", "l3"]` | `Selected` blank, `CountRows(SelectedItems)` 0, `SelectMultiple` **true**, 328×135 |
| `Timer` | — | `Value` 0, `Duration` **60000**, `Repeat` false, `AutoStart` false, `AutoPause` true, `Text` « 00:00:00 », 160×40 |
| `HtmlViewer` | voir plus bas | 200×40, `Size` 13 |
| `Circle` | — | 100×100, `Fill` `#796618ff` |
| `Arrow` | — | 50×50, `Fill` `#796618ff` ; rendu : flèche droite dans un cercle cerclé, sur fond transparent |

### Interactions

| Action | Résultat |
|---|---|
| Liste déroulante : ouverture | la zone prend un fond jaune vif ; liste a / b / c, la ligne sélectionnée (a) sur fond primaire |
| Choix de « b » | `Selected.Value` b, `OnChange` 1 |
| Clic sur la case | `Value` true, `OnCheck` 1, `OnUncheck` 0 |
| Clic sur l'interrupteur | `Value` true, `OnChange` 1, `OnCheck` 1, `OnUncheck` 0 |
| Clic sur « y » | `Selected.Value` y, `OnChange` 1 |
| Clic sur la 5e étoile | `Value` 5, `OnChange` 1 |
| ListBox : clic sur l2 puis sur l3 | **les deux** sélectionnées (un simple clic ajoute), `Selected.Value` l3 (dernier cliqué), `CountRows(SelectedItems)` 2, `OnChange` 2 |
| ComboBox : ouverture | champ de recherche en haut, liste « **Item 1, Item 2, Item 3, Item 4…** » au lieu de p / q / r |
| ComboBox : clic sur Item 1 | étiquette « Item 1 × » sur fond jaune, la liste **reste ouverte** (sélection multiple par défaut), `OnChange` |
| ComboBox : deuxième clic au même endroit (Item 1, la liste ayant glissé) | désélection ; fin : `Selected` blank, `CountRows(SelectedItems)` 0, `OnChange` 2 |
| Clic sur le Timer | démarre : `OnTimerStart` 1 ; `Value` en ms (6634 après ≈ 6 s), `Text` = temps **écoulé** (« 00:00:06 ») |
| Fin du Timer | `Value` 60000, `Text` « 00:01:00 », `OnTimerEnd` 1, arrêt (`Repeat` false) |
| DatePicker : clic sur l'icône | calendrier : en-tête sur fond primaire « jeudi / novembre / 12 / 2026 » ; flèches mois ; mois et année « novembre 2026 » ; semaine **commençant le dimanche** (dim lun mar mer jeu ven sam) malgré fr-FR ; jour courant sur fond primaire ; boutons « OK » et « Annuler » |
| Clic sur le 20 | `SelectedDate` inchangé, pas d'`OnChange` |
| OK | `SelectedDate` 20 novembre 2026, `OnChange` 1 |
| Slider : clic sur la poignée | `Value` 51, `OnChange` +1 |
| Slider : flèche droite × 5 | `Value` 56, `OnChange` +5 (un par touche) |

### `HtmlViewer`

`HtmlText` posé :

```
<p>par <b>gras</b> <i>it</i> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png' width='40'>
```

À l'écran (200×40) : « par **gras** *it* lien » sur une ligne, la suite coupée par la hauteur, avec une barre de défilement verticale. Le traitement des balises (`script`, `style`, `img`, lien) est à lire dans le DOM.

### Verdicts

| Mesure | Verdict |
|---|---|
| Défauts | ➕ voir table |
| `DropDown` : `Default` | ➕ sans `Default`, la 1re ligne est sélectionnée |
| `CheckBox` : `OnChange` | ➕ n'existe pas ; `OnCheck`/`OnUncheck` seulement |
| `Toggle` : `TrueText`/`FalseText` | ✅ « Activée » / « Désactivée » ; `OnChange` et `OnCheck` partent tous deux |
| `Radio` : `Selected` | ✅ blank sans `Default` |
| `Slider` : rythme d'`OnChange` | ➕ une fois au chargement, une fois par cran clavier ; ✅ au glissé continu (aperçu Studio, `Screen12`, `cSL`, compteur `nSL`) : glissé de 50 à 100 par l'utilisateur → `val=100 n=1` ; glissé de 100 à 29 (`left_click_drag`) → `val=29 n=2` ; glissé lent par l'utilisateur de 29 à 100 → `val=100 n=3` : **+1 par glissé continu**, lent ou rapide. pendant le glissé lent, l'utilisateur voit `Value` changer progressivement mais `nSL` ne s'incrémente qu'**au relâchement** : `Value` suit en direct, `OnChange` part une fois, à la fin |
| `DatePicker` | ➕ choix validé par OK seulement ; semaine commençant le dimanche |
| `ComboBox` | ➕ sélection multiple par défaut. « Item N » : ✅ **reproduit** sur `cCMB` (`Screen12`, aperçu Studio, liste ouverte : « Item 1 », « Item 2 », … plus de 6 lignes, barre de défilement) alors que sa formule `Items` vaut `["p"; "q"; "r"]` ; `cCMB.DisplayFields` valait **`["Value1"]`** (défaut du catalogue, colonne des données d'exemple). Avec `DisplayFields: =["Value"]` puis `Items` réécrit à l'identique : la liste affiche des lignes **vides** (toujours plus de 3, barre de défilement) : la liste reste alimentée par les données d'exemple, pas par `Items`. Un autre ComboBox, `cmbA2` (`Screen20`, mêmes `Items`, aucun `DisplayFields` dans le YAML collé) a `DisplayFields: ["Value"]` (dérivé par Studio) et affiche p, q, r ; sélection de `q` affichée `q` (puce « q × » sans `SelectMultiple: false`). Les YAML exportés (Ctrl+C) de `cCMB` et `cmbA2` sont identiques à l'`OnChange` et à la position près (`DisplayFields` et `SearchFields: =["Value"]`, `Items: =["p", "q", "r"]`). **Test décisif** : le YAML de `cCMB` recollé dans le même `Screen12` (`cCMB_1`) affiche **p, q, r**, alors que l'original, au même moment, affiche toujours des lignes d'exemple vides. Donc : ni le YAML, ni l'écran ne sont en cause ; c'est un **état caché du contrôle d'origine** (non visible dans son YAML) qui lui faisait garder les données d'exemple du catalogue (`DisplayFields: ["Value1"]`, lignes « Item N ») malgré des `Items` corrects. Origine de cet état non établie. Conséquence pour le runtime : le « Item N » est un artefact du contrôle collé à l'origine, pas un comportement du `ComboBox` ; `Items` d'un `ComboBox` classique avec un tableau de texte donne bien les valeurs. `cCMB.DisplayFields` laissé à `["Value"]`, `cCMB_1` laissé dans `Screen12` |
| `Timer` | ✅ `Value` en ms, `Text` = écoulé, `OnTimerStart`/`OnTimerEnd` |
| `Rating` | ✅ `Value` 3 par défaut, clic → valeur de l'étoile ; survol (aperçu Studio, `Screen12`, `cRT`, `Value` 3) : la souris sur la 5e étoile remplit les 5 étoiles, sur la 1re ne remplit que la 1re : **aperçu de remplissage jusqu'à l'étoile survolée**, sans clic ; `Value` non relu pendant le survol |
| `ListBox` | ➕ `SelectMultiple` vrai par défaut : un clic ajoute à la sélection |
| `Lookup`, `Attachments`, `AddMedia` | voir la section « `Lookup`, `Attachments`, `AddMedia` posés seuls » |
| Look, états, accessibilité, icônes | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## DataTable et ModernDataGrid

Écran `Screen14`, aperçu Studio. Les deux contrôles reçoivent `Items: =ForAll(Sequence(30), {n: Value, t: "Ligne " & Value, d: Date(2026, 1, Value)})`.

- `dtA` (`DataTable`, 600×300) : colonnes `DataTableColumn`, `Variant` Number / Textual / DateTime, `FieldName` `"n"` / `"t"` / `"d"`, `FieldDisplayName` N / Texte / Date, `Text: =ThisItem.<champ>`.
- `mdg` (`ModernDataGrid`, 700×300, `OnChange: =Set(nMdg, nMdg + 1)`) : colonnes `ModernDataGridColumn`, mêmes `Variant`, `FieldName` et `FieldDisplayName`.

Lecture par labels (sorties du catalogue).

### DataTable

| Mesure | Valeur |
|---|---|
| `Selected.n` au chargement | **1** (1re ligne, surlignée) |
| `HeadingFill` / `HeadingColor` | `#796618ff` (Primary) / `#ffffffff` |
| `HeadingSize` / `HeadingFontWeight` | 13 / normal |
| `SelectedFill` / `SelectedColor` | **`#efc908ff`** / `#000000ff` |
| `HoverFill` | `#ffd929ff` |
| `Fill` / `Color` / `Size` | `#00000000` / `#000000ff` / 13 |
| `NoDataText` | « Nous n'avons trouvé aucune donnée à afficher pour l'instant » |
| Colonnes `Width` / `AutoWidth` / `Order` | 198 / true / −1, pour les trois |
| Rendu | en-tête plein sur fond primaire, séparateurs jaunes entre en-têtes ; dates « 1 janvier 2026 » ; barres de défilement horizontale et verticale |
| Clic sur la ligne 3 | `Selected.n` 3, ligne surlignée |

### ModernDataGrid

| Mesure | Valeur |
|---|---|
| Rendu au chargement | colonne de cases à cocher + case « tout » dans l'en-tête ; colonnes affichées **Date, Texte, N** (ordre **inverse** du YAML) ; **cellules vides** pour les 30 lignes |
| `Selected` / `CountRows(SelectedItems)` au chargement | blank / blank |
| `Size` / `Color` | 14 / `null` |
| Colonnes `Width` | 150 / 150 / 150 |
| Cases des lignes 2 puis 4 cochées | `CountRows(SelectedItems)` 2, `Selected.n` **4** (dernière cochée), `OnChange` 2 ; lignes cochées sur fond jaune ; case d'en-tête à l'état intermédiaire |
| Clic sur l'en-tête « N » | flèche ↑ dans l'en-tête (tri ascendant) ; cellules toujours vides |

### Verdicts

| Mesure | Verdict |
|---|---|
| DataTable : en-têtes, couleurs, tailles | ✅ voir table ; ➕ `AutoWidth` vrai mais colonnes à 198 |
| DataTable : `Selected` | ➕ 1re ligne au chargement, puis ligne cliquée |
| ModernDataGrid : colonnes | ➕ ordre inverse du YAML. Cellules vides de `Screen14` : ✅ **expliquées** par le YAML lui-même, dont les colonnes portaient le jeton de modèle `%QUALIFIED_DATACARD_FIELD_VALUE.ID%` au lieu d'une formule. Avec `Text: =ThisItem.t` (Textual) et `Text: =Text(ThisItem.d, "yyyy-mm-dd")` (DateTime), les cellules s'affichent sur une table en mémoire (`Screen20`, aperçu). colonne `Number` : ✅ **expliquée** (trouvée à la main par l'utilisateur dans `Screen20`). Cellules vides avec `Value: =ThisItem.n` (et `=Text(ThisItem.n)`) tant que `FieldVariantName` valait le jeton `="%DATACARD_FIELD_VARIANT_NAME.ID%"`. Une colonne ajoutée par l'interface de Studio (`n_Colonne1`, `IsLocked: true`) a `FieldVariantName: ="numberColumn"` et `Value: =ThisItem.n` : elle affiche 1 à 5. Propriétés de la variante `Number` (liste Studio) : `ContentLanguage`, `FieldDisplayName`, `Icon`, `Value`, `Visible`, `Width` ; avec `Icon: ="Airplane"` et `Value: =12`, la colonne affiche une icône dans chaque ligne. L'annexe `Screen14` garde les jetons tels que collés |
| ModernDataGrid : sélection | ➕ multiple par défaut (cases), `Selected` = dernière ligne cochée, `OnChange` à chaque case |
| ModernDataGrid : tri | ✅ tri au clic d'en-tête (flèche) |
| Look au pixel, `aria`, clavier | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## `Lookup`, `Attachments`, `AddMedia` posés seuls

`Screen15`, contrôles posés par collage YAML, valeurs lues par des `Label` dans l'éditeur Studio (pas au player publié ni en aperçu). Annexe : [Screen15](#screen15--lookup-attachments-addmedia).

| Contrôle | Propriété | Valeur lue |
|---|---|---|
| `Lookup` | `Height` / `Width` | 40 / 328 |
| | `Valid` / `DisplayMode` | `true` / `Edit` |
| | `Items` | blank : `CountRows(lkp.Items)` est vide (`DataSource: =Contacts` posé ; posé avec un `DisplayFields` invalide, voir plus bas : même résultat avec `DisplayFields: =1`) |
| | `SelectedText`, `Selected` | `Text(lkp.SelectedText)` et `Text(lkp.Selected)` étaient en erreur parce que ce sont des **enregistrements** (de la table source), pas du texte : `Text()` n'en accepte pas. Lus par champ (`lkCx.Selected.pptst_nom`, `lkCx.SelectedText.pptst_nom`) dans une carte de formulaire : vides (voir plus bas) |
| `Attachments` | `Height` (posé à 200) / `Width` | 200 / 330 (catalogue : 520 / 575) |
| | `MaxAttachments` | 6 |
| | `CountRows(Attachments)` | 0 |
| | `AddAttachmentText` | `Joindre un fichier` |
| | `NoAttachmentsText` | `Il n'y a aucun fichier joint.` |
| | `MaxAttachmentsText` | `Le nombre maximal de fichiers est atteint.` |
| `AddMedia` | `Height` (posé à 200) / `Width` | 200 / 328 (catalogue : 432 / 575) |
| | `Text` | `Appuyer ou cliquer pour ajouter une image` |
| | `ChangePictureText` | `Modifier l'image` |
| | `FileName`, `Media`, `Error` | vides |

Collage refusé pour `Lookup` avec `Items` ou `SearchFields` (PA2108 : propriété inconnue) : ce sont des sorties, pas des entrées.

| Verdict | |
|---|---|
| Rendu vide de `Attachments`, `AddMedia` | ✅ relevé (textes et tailles ci-dessus) |
| `Lookup` dans une carte `ClassicLookupEdit` (colonne lookup Dataverse `Projet`), aperçu Studio | ❌ sans effet dans cette configuration (refait avec `DisplayFields` et `Item` du formulaire corrects : même résultat ; cause non établie, une carte générée par Studio n'a pas été obtenue) : rendu d'une liste déroulante à chevron, **vide** alors que la tâche a un `Projet` (`Default: =Parent.Default`, `DataSource: ='Projets pp'`, `DisplayFields: =1` ; `DisplayFields` est un **nombre**, `["pptst_nom"]` donne « Valeur Number attendue » mais le résultat est le même) ; liste ouverte : « Affichage de 0 résultat(s) » ; frappe dans le champ sans effet ; `CountRows(Items)`, `Selected.pptst_nom`, `SelectedText.pptst_nom` vides alors que la tâche et le projet existent. `CountRows(Items)` est **vide** (pas 0) : `Items` n'est pas initialisé. Aucune page Microsoft Learn pour ce contrôle ; la doc dit qu'une colonne lookup Dataverse ou SharePoint est rendue par un Drop down / ComboBox dans une appli générée |
| Carte d'une colonne lookup Dataverse (`Projet`), générée par Studio (formulaire inséré à la main) | ✅ `Variant: ClassicComboBoxEdit`, contrôle **`Classic/ComboBox`** (pas `Lookup`) : `Items: =Choices([@'Tâches pp'].pptst_Projet)`, `DefaultSelectedItems: =Parent.Default`, `DisplayFields: =["pptst_nom"]`, `SearchFields: =["pptst_nom"]`, champ affiché « Rechercher des éléments » ; fonctionne. Studio ne génère jamais le contrôle `Lookup` pour un formulaire |
| `Lookup` : disponibilité | ➕ présent dans le catalogue (`controls.json`), accepté au collage YAML, mais **absent du menu Insérer** de Studio (constaté par l'utilisateur) : contrôle caché ou hérité |
| `Lookup` : formules | ➕ `SelectedText` est un enregistrement de la table source (`JSON` refusé : contient un fichier multimédia ; `.Value` inconnu) ; `Form.Item` n'est pas lisible |
| `Attachments`, `AddMedia` avec fichiers | ✅ aperçu Studio, fichier joint à la main par l'utilisateur : `att` → `CountRows(Attachments)` **1**, ligne avec icône de document, nom (tronqué par la largeur) suivi de « Non enreg… » (non enregistré) et d'une croix de suppression, lien « Joindre un fichier » conservé sous la liste, `MaxAttachments` 6, textes inchangés. `am` → `FileName` **`logo.png`**, `Media` **`appres://blobmanager/<id>/2`**, `Error` vide, texte « Modifier l'image » (bouton au centre du cadre) ; `AddMedia` **n'affiche pas l'image** (cadre + bouton seulement, constaté par l'utilisateur) : il faut un contrôle Image avec `Image: =am.Media` (l'utilisateur l'a ajouté : le logo s'affiche). Avec un 2e fichier (`test.fx`) puis un fichier trop gros : `CountRows(Attachments)` **2** ; 3 lignes visibles : les deux fichiers (« Non enregistré ») et une **ligne rouge** « Fichier trop volumineux. 10 … » (texte tronqué par la largeur, pas de bulle au survol) avec icône d'erreur et croix ; la ligne en erreur **n'est pas comptée** dans les pièces jointes ; le lien « Joindre un fichier » reste en dernière ligne (fond primaire quand il a le focus). Composant élargi (`w=685`) : message complet **« Fichier trop volumineux. 10 Mo maximum »** (la troncature venait de la largeur de 330). À **6 fichiers** (`n=6`, `max=6`) : le lien « Joindre un fichier » est **remplacé** par le texte « Le nombre maximal de fichiers est atteint. » (`MaxAttachmentsText`), la ligne rouge reste affichée et non comptée, la liste défile (barre verticale à droite, hauteur 200), les `.png` ont une icône d'image (les autres fichiers une icône de document). **Suppression** (clic sur la croix de `test.fx`, 2e ligne) : `CountRows(Attachments)` **6 → 5**, la ligne disparaît, les suivantes remontent ; la ligne survolée prend un fond jaune et la croix un cadre pointillé (focus) ; `am` inchangé (`FileName` toujours `logo.png`). Note : une pièce jointe n'existe que le temps de l'aperçu (Échap ou relance de l'aperçu les vide). ⛔ player publié |
| Valeurs au player publié | ⛔ non republié ; seules les valeurs de l'éditeur sont lues |

## Formulaire : `Layout` et `NumberOfColumns`

`Screen16`, aperçu Studio, deux copies de `Form1` de `Screen11` (cartes Projet, Version Number, Titre ; `Item: =First('Tâches pp')`), valeurs lues par `Copy(lbH.Text & lbN.Text)` puis `Get-Clipboard`. Seuls changent `Layout`, `NumberOfColumns`, `Width` et la position.

| Formulaire | YAML | `Width` × `Height` | Carte Projet `X,Y,W,H` | Carte Version Number | Carte Titre |
|---|---|---|---|---|---|
| `Form1H` | `Layout: Horizontal` | 800 × 500 | 0,0,266,99 | 266,0,266,99 | 532,0,266,99 |
| `Form1N` | `Layout: Vertical`, `NumberOfColumns: =1`, `Width: =400` | 400 × 500 | 0,0,266,99 | 0,99,266,**76** | 0,175,266,99 |

- `Layout: Horizontal` : positions identiques à celles de `Screen11` (`Layout: Vertical`), 3 colonnes de 266.
- `NumberOfColumns: =1` : une colonne, cartes empilées ; leur largeur reste **266** (le formulaire en fait 400) ; la carte en vue (Version Number) mesure 76 de haut, contre 99 en édition.
- Rendu : les cartes ne s'étirent pas à la largeur du formulaire.

YAML : celui de `Form1` de [Screen11](#screen11--form--datacard), renommé (suffixe `H` / `N` sur les contrôles) avec les changements ci-dessus ; labels `lbH` et `lbN` : `"<form>=" & Form.Width & "x" & Form.Height` puis `X,Y,Width,Height` de chaque carte.

## Données de test laissées sur gd-dev

Aucune. Les lignes `RS-photo` (`Projets pp`), `RS-form` (`Tâches pp`) et `RS-lk` ont été supprimées (compte relu à 0 par `Copy`). L'association N-N Essai `Enfant` ↔ `Grondin` a été retirée puis rétablie.

## Annexe : YAML des écrans de relevé

App « Relevés » (gd-dev), un écran par lot, obtenus par « Copier » sur l'écran dans l'arborescence. Screen13 (icônes) est généré : un Classic/Icon 64×64 par valeur de l'énumération Icon (180, liste dans canvas/reference/controls.json), nommé ic<Nom>, X: =10 + (i % 18) * 75, Y: =10 + floor(i / 18) * 70.

À coller par blocs : voir la méthode d'en-tête (YAML dans le presse-papiers, clic droit sur le canevas, Échap, clic, Ctrl+V).

### Screen10 : Gallery

```yaml
Screens:
  Screen10:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - galA:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =400
            Items: =AddColumns(Sequence(Coalesce(gN, 50)), t, "Ligne " & Value)
            OnSelect: |-
              =Collect(colEv, {s: "gal", v: galA.Selected.Value})
            Width: =300
            X: =10
            Y: =10
          Children:
            - lblA:
                Control: Label@2.5.1
                Properties:
                  Height: =30
                  Text: =ThisItem.t
                  Width: =200
            - btnA:
                Control: Classic/Button@2.2.0
                Properties:
                  Height: =30
                  OnSelect: |-
                    =Collect(colEv, {s: "child", v: ThisItem.Value, sel: galA.Selected.Value})
                  Text: ="b" & ThisItem.Value
                  Width: =60
                  X: =200
      - galB:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Default: =First(Filter(AddColumns(Sequence(50), t, "Ligne " & Value), Value = 5))
            Height: =200
            Items: =AddColumns(Sequence(50), t, "Ligne " & Value)
            Width: =200
            X: =320
            Y: =10
          Children:
            - lblB:
                Control: Label@2.5.1
                Properties:
                  Text: =ThisItem.t
      - galH:
          Control: Gallery@2.15.0
          Variant: Horizontal
          Properties:
            Height: =190
            Items: =Sequence(10)
            Width: =400
            X: =320
            Y: =220
          Children:
            - lblH:
                Control: Label@2.5.1
                Properties:
                  Text: =ThisItem.Value
      - galF:
          Control: Gallery@2.15.0
          Variant: BrowseLayout_Flexible_SocialFeed_ver5.0
          Properties:
            Height: =400
            Items: =AddColumns(Sequence(4), txt, Concat(Sequence(Value * 12), "mot ", ""))
            Width: =320
            X: =740
            Y: =10
          Children:
            - lblF:
                Control: Label@2.5.1
                Properties:
                  AutoHeight: =true
                  Text: =ThisItem.txt
                  Width: =280
            - btnF:
                Control: Classic/Button@2.2.0
                Properties:
                  Height: =24
                  OnSelect: |-
                    =Collect(colF, {v: ThisItem.Value, lh: lblF.Height, th: Parent.TemplateHeight, bY: Self.Y})
                  Text: ="f" & ThisItem.Value
                  Width: =60
                  Y: =lblF.Y + lblF.Height
      - btnG40:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(gN, 40)
            Text: ="Items 40"
            Width: =150
            X: =1100
            Y: =10
      - btnG50:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(gN, 50)
            Text: ="Items 50"
            Width: =150
            X: =1100
            Y: =50
      - btnG10:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(gN, 10)
            Text: ="Items 10"
            Width: =150
            X: =1100
            Y: =90
      - btnGClr:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Clear(colEv); Clear(colF)
            Text: ="Vider ev"
            Width: =150
            X: =1100
            Y: =130
      - btnGCopy:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({a: {ts: galA.TemplateSize, tp: galA.TemplatePadding, sb: galA.ShowScrollbar, sn: galA.ShowNavigation, ns: galA.NavigationStep, tr: Text(galA.Transition), wc: galA.WrapCount, th: galA.TemplateHeight, tw: galA.TemplateWidth, sel: galA.Selected.Value, selBlank: IsBlank(galA.Selected), cnt: galA.AllItemsCount, nAll: CountRows(galA.AllItems), vi: galA.VisibleIndex}, b: {sel: galB.Selected.Value, ts: galB.TemplateSize}, h: {ts: galH.TemplateSize, tp: galH.TemplatePadding, th: galH.TemplateHeight, tw: galH.TemplateWidth, sb: galH.ShowScrollbar, wc: galH.WrapCount}, f: {ts: galF.TemplateSize, th: galF.TemplateHeight, sel: galF.Selected.Value}, ev: colEv, cf: colF}))
            Text: ="Copier"
            Width: =150
            X: =1100
            Y: =170
      - btnC1:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({ts: galA.TemplateSize, tp: galA.TemplatePadding, sb: galA.ShowScrollbar, sn: galA.ShowNavigation, ns: galA.NavigationStep, tr: Text(galA.Transition), wc: galA.WrapCount, th: galA.TemplateHeight, tw: galA.TemplateWidth, sel: galA.Selected.Value, selBlank: IsBlank(galA.Selected), nAll: CountRows(galA.AllItems), bsel: galB.Selected.Value, hts: galH.TemplateSize, htp: galH.TemplatePadding, hth: galH.TemplateHeight, htw: galH.TemplateWidth, hwc: galH.WrapCount, fts: galF.TemplateSize, fth: galF.TemplateHeight, ev: colEv, cf: colF}))
            Text: ="C1"
            Width: =150
            X: =1100
            Y: =220
      - btnC2:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({cnt: galA.AllItemsCount}))
            Text: ="C2"
            Width: =150
            X: =1100
            Y: =260
      - btnC3:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({vi: galA.VisibleIndex}))
            Text: ="C3"
            Width: =150
            X: =1100
            Y: =300
      - btnC4:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({ts: galA.TemplateSize, tp: galA.TemplatePadding, sb: galA.ShowScrollbar, sn: galA.ShowNavigation, ns: galA.NavigationStep, wc: galA.WrapCount, th: galA.TemplateHeight, tw: galA.TemplateWidth, sel: galA.Selected.Value, selBlank: IsBlank(galA.Selected), nAll: CountRows(galA.AllItems), cnt: galA.AllItemsCount, vi: galA.VisibleIndex, bsel: galB.Selected.Value, bvi: galB.VisibleIndex, hts: galH.TemplateSize, htp: galH.TemplatePadding, hth: galH.TemplateHeight, htw: galH.TemplateWidth, hwc: galH.WrapCount, fts: galF.TemplateSize, fth: galF.TemplateHeight, fsel: galF.Selected.Value}))
            Text: ="C4"
            Width: =100
            X: =1260
            Y: =10
      - btnC5:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(Text(galA.Transition))
            Text: ="C5"
            Width: =100
            X: =1260
            Y: =50
      - btnC6:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(JSON(colEv))
            Text: ="C6"
            Width: =100
            X: =1260
            Y: =90
      - btnC7:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(JSON(colF))
            Text: ="C7"
            Width: =100
            X: =1260
            Y: =130
      - lp0:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.ts=" & galA.TemplateSize
            Width: =700
            X: =10
            Y: =420
      - lp1:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.tp=" & galA.TemplatePadding
            Width: =700
            X: =10
            Y: =433
      - lp2:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.sb=" & galA.ShowScrollbar
            Width: =700
            X: =10
            Y: =446
      - lp3:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.sn=" & galA.ShowNavigation
            Width: =700
            X: =10
            Y: =459
      - lp4:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.ns=" & galA.NavigationStep
            Width: =700
            X: =10
            Y: =472
      - lp5:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.tr=" & galA.Transition
            Width: =700
            X: =10
            Y: =485
      - lp6:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.wc=" & galA.WrapCount
            Width: =700
            X: =10
            Y: =498
      - lp7:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.th=" & galA.TemplateHeight
            Width: =700
            X: =10
            Y: =511
      - lp8:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.tw=" & galA.TemplateWidth
            Width: =700
            X: =10
            Y: =524
      - lp9:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.sel=" & galA.Selected.Value
            Width: =700
            X: =10
            Y: =537
      - lp10:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.selBlank=" & IsBlank(galA.Selected)
            Width: =700
            X: =10
            Y: =550
      - lp11:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.cnt=" & galA.AllItemsCount
            Width: =700
            X: =10
            Y: =563
      - lp12:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.vi=" & galA.VisibleIndex
            Width: =700
            X: =10
            Y: =576
      - lp13:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="b.sel=" & galB.Selected.Value
            Width: =700
            X: =10
            Y: =589
      - lp14:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="b.vi=" & galB.VisibleIndex
            Width: =700
            X: =10
            Y: =602
      - lp15:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.ts=" & galH.TemplateSize
            Width: =700
            X: =10
            Y: =615
      - lp16:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.tp=" & galH.TemplatePadding
            Width: =700
            X: =10
            Y: =628
      - lp17:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.th=" & galH.TemplateHeight
            Width: =700
            X: =10
            Y: =641
      - lp18:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.tw=" & galH.TemplateWidth
            Width: =700
            X: =10
            Y: =654
      - lp19:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.wc=" & galH.WrapCount
            Width: =700
            X: =10
            Y: =667
      - lp20:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="f.ts=" & galF.TemplateSize
            Width: =700
            X: =10
            Y: =680
      - lp21:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="f.th=" & galF.TemplateHeight
            Width: =700
            X: =10
            Y: =693
      - lp22:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="f.sel=" & galF.Selected.Value
            Width: =700
            X: =10
            Y: =706
      - lp23:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="ev=" & Concat(colEv, s & ":" & v & "/" & sel, " ")
            Width: =700
            X: =10
            Y: =719
      - lp24:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="cf=" & Concat(colF, v & ":" & lh & "/" & th & "/" & bY, " ")
            Width: =700
            X: =10
            Y: =732
      - lp25:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="gN=" & gN
            Width: =700
            X: =10
            Y: =745
      - btnLp:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(lp0.Text & " | " & lp1.Text & " | " & lp2.Text & " | " & lp3.Text & " | " & lp4.Text & " | " & lp5.Text & " | " & lp6.Text & " | " & lp7.Text & " | " & lp8.Text & " | " & lp9.Text & " | " & lp10.Text & " | " & lp11.Text & " | " & lp12.Text & " | " & lp13.Text & " | " & lp14.Text & " | " & lp15.Text & " | " & lp16.Text & " | " & lp17.Text & " | " & lp18.Text & " | " & lp19.Text & " | " & lp20.Text & " | " & lp21.Text & " | " & lp22.Text & " | " & lp23.Text & " | " & lp24.Text & " | " & lp25.Text)
            Text: ="LP"
            Width: =100
            X: =1260
            Y: =170
      - btnCnt:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy("essais=" & CountRows('Essais pp') & " contacts=" & CountRows(Contacts) & " projets=" & CountRows('Projets pp') & " taches=" & CountRows('Tâches pp'))
            Text: ="Compter"
            Width: =100
            X: =1260
            Y: =220
```

### Screen11 : Form / DataCard

```yaml
Screens:
  Screen11:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - Form1:
          Control: Form@2.4.4
          Variant: Classic
          Layout: Vertical
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            DataSource: "='Tâches pp' "
            Item: =gItem
            OnFailure: |-
              =Collect(colFs, {e: "failure", mode: Text(Form1.Mode), ls: Form1.Error})
            OnReset: |-
              =Collect(colFs, {e: "reset", mode: Text(Form1.Mode), ls: ""})
            OnSuccess: |-
              =Collect(colFs, {e: "success", mode: Text(Form1.Mode), ls: Form1.LastSubmit.Titre})
            X: =40
            Y: =40
          Children:
            - Projet_DataCard1:
                Control: TypedDataCard@1.0.7
                Variant: ClassicComboBoxEdit
                IsLocked: true
                Properties:
                  BorderColor: =RGBA(89, 0, 0, 1)
                  DataField: ="pptst_Projet"
                  Default: =ThisItem.Projet
                  DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,pptst_Projet)
                  Required: =false
                  Update: =DataCardValue1.Selected
                  Width: =266
                  X: =0
                  Y: =0
                Children:
                  - DataCardKey1:
                      Control: Label@2.5.1
                      MetadataKey: FieldName
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =34
                        Text: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        Wrap: =false
                        X: =30
                        Y: =10
                  - DataCardValue1:
                      Control: Classic/ComboBox@2.4.0
                      MetadataKey: FieldValue
                      Properties:
                        BorderColor: =If(IsBlank(Parent.Error), Parent.BorderColor, Color.Red)
                        ChevronBackground: =RGBA(164, 38, 44, 1)
                        ChevronFill: =RGBA(255, 255, 255, 1)
                        ChevronHoverBackground: =ColorFade(RGBA(164, 38, 44, 1), -20%)
                        ChevronHoverFill: =RGBA(255, 255, 255, 1)
                        DefaultSelectedItems: =Parent.Default
                        DisplayMode: =Parent.DisplayMode
                        Font: =Font.'Open Sans'
                        HoverFill: =RGBA(222, 179, 184, 1)
                        Items: =Choices([@'Tâches pp'].pptst_Projet)
                        PaddingLeft: =If(Self.DisplayMode = DisplayMode.Edit, 5, 0)
                        PressedColor: =RGBA(255, 255, 255, 1)
                        PressedFill: =RGBA(89, 0, 0, 1)
                        SelectMultiple: =false
                        SelectionColor: =RGBA(255, 255, 255, 1)
                        SelectionFill: =RGBA(164, 38, 44, 1)
                        Tooltip: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardKey1.Y + DataCardKey1.Height + 5
                  - ErrorMessage1:
                      Control: Label@2.5.1
                      MetadataKey: ErrorMessage
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(168, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        FontWeight: =FontWeight.Semibold
                        Height: =10
                        Live: =Live.Assertive
                        PaddingBottom: =0
                        PaddingLeft: =0
                        PaddingRight: =0
                        PaddingTop: =0
                        Size: =14
                        Text: =Parent.Error
                        Visible: =Parent.DisplayMode=DisplayMode.Edit
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardValue1.Y + DataCardValue1.Height
                  - StarVisible1:
                      Control: Label@2.5.1
                      MetadataKey: FieldRequired
                      Properties:
                        Align: =Align.Center
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =DataCardKey1.Height
                        Text: ="*"
                        Visible: =And(Parent.Required, Parent.DisplayMode=DisplayMode.Edit)
                        Width: =30
                        Wrap: =false
                        Y: =DataCardKey1.Y
            - Version Number_DataCard1:
                Control: TypedDataCard@1.0.7
                Variant: ClassicTextualView
                IsLocked: true
                Properties:
                  BorderColor: =RGBA(89, 0, 0, 1)
                  DataField: ="versionnumber"
                  Default: =ThisItem.'Version Number'
                  DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,versionnumber)
                  Required: =false
                  Width: =266
                  X: =1
                  Y: =0
                Children:
                  - DataCardKey2:
                      Control: Label@2.5.1
                      MetadataKey: FieldName
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =34
                        Text: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        Wrap: =false
                        X: =30
                        Y: =10
                  - DataCardValue2:
                      Control: Label@2.5.1
                      MetadataKey: FieldValue
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(89, 0, 0, 1)
                        DisplayMode: =Parent.DisplayMode
                        Font: =Font.'Open Sans'
                        Height: =27
                        PaddingLeft: =0
                        PaddingRight: =0
                        PaddingTop: =0
                        Text: =Parent.Default
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardKey2.Y + DataCardKey2.Height + 5
            - Titre_DataCard1:
                Control: TypedDataCard@1.0.7
                Variant: ClassicTextualEdit
                IsLocked: true
                Properties:
                  BorderColor: =RGBA(89, 0, 0, 1)
                  DataField: ="pptst_titre"
                  Default: =ThisItem.Titre
                  DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,pptst_titre)
                  MaxLength: =DataSourceInfo([@'Tâches pp'], DataSourceInfo.MaxLength, pptst_titre)
                  Required: =true
                  Update: =DataCardValue3.Text
                  Width: =266
                  X: =2
                  Y: =0
                Children:
                  - DataCardKey3:
                      Control: Label@2.5.1
                      MetadataKey: FieldName
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =34
                        Text: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        Wrap: =false
                        X: =30
                        Y: =10
                  - DataCardValue3:
                      Control: Classic/TextInput@2.3.2
                      MetadataKey: FieldValue
                      Properties:
                        BorderColor: =If(IsBlank(Parent.Error), Parent.BorderColor, Color.Red)
                        Default: =Parent.Default
                        DelayOutput: =true
                        DisplayMode: =Parent.DisplayMode
                        Font: =Font.'Open Sans'
                        HoverBorderColor: =RGBA(89, 0, 0, 1)
                        HoverFill: =RGBA(222, 179, 184, 1)
                        MaxLength: =Parent.MaxLength
                        PaddingLeft: =5
                        RadiusBottomLeft: =0
                        RadiusBottomRight: =0
                        RadiusTopLeft: =0
                        RadiusTopRight: =0
                        Tooltip: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardKey3.Y + DataCardKey3.Height + 5
                  - ErrorMessage2:
                      Control: Label@2.5.1
                      MetadataKey: ErrorMessage
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(168, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        FontWeight: =FontWeight.Semibold
                        Height: =10
                        Live: =Live.Assertive
                        PaddingBottom: =0
                        PaddingLeft: =0
                        PaddingRight: =0
                        PaddingTop: =0
                        Size: =14
                        Text: =Parent.Error
                        Visible: =Parent.DisplayMode=DisplayMode.Edit
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardValue3.Y + DataCardValue3.Height
                  - StarVisible2:
                      Control: Label@2.5.1
                      MetadataKey: FieldRequired
                      Properties:
                        Align: =Align.Center
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =DataCardKey3.Height
                        Text: ="*"
                        Visible: =And(Parent.Required, Parent.DisplayMode=DisplayMode.Edit)
                        Width: =30
                        Wrap: =false
                        Y: =DataCardKey3.Y
      - fp0:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="mode=" & Text(Form1.Mode)
            Width: =460
            X: =900
            Y: =10
      - fp1:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="dm=" & Text(Form1.DisplayMode)
            Width: =460
            X: =900
            Y: =24
      - fp2:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="valid=" & Form1.Valid
            Width: =460
            X: =900
            Y: =38
      - fp3:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="unsaved=" & Form1.Unsaved
            Width: =460
            X: =900
            Y: =52
      - fp4:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="error=" & Form1.Error
            Width: =460
            X: =900
            Y: =66
      - fp5:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="errkind=" & Text(Form1.ErrorKind)
            Width: =460
            X: =900
            Y: =80
      - fp6:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="ls=" & Form1.LastSubmit.Titre
            Width: =460
            X: =900
            Y: =94
      - fp7:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="upd=" & Form1.Updates.Titre
            Width: =460
            X: =900
            Y: =108
      - fp8:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="cols=?"
            Width: =460
            X: =900
            Y: =122
      - fp9:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="fw=" & Form1.Width
            Width: =460
            X: =900
            Y: =136
      - fp10:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="fh=" & Form1.Height
            Width: =460
            X: =900
            Y: =150
      - fp11:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="c1=" & Projet_DataCard1.X & "," & Projet_DataCard1.Y & "," & Projet_DataCard1.Width & "," & Projet_DataCard1.Height
            Width: =460
            X: =900
            Y: =164
      - fp12:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="c2=" & 'Version Number_DataCard1'.X & "," & 'Version Number_DataCard1'.Y & "," & 'Version Number_DataCard1'.Width & "," & 'Version Number_DataCard1'.Height
            Width: =460
            X: =900
            Y: =178
      - fp13:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="c3=" & Titre_DataCard1.X & "," & Titre_DataCard1.Y & "," & Titre_DataCard1.Width & "," & Titre_DataCard1.Height
            Width: =460
            X: =900
            Y: =192
      - fp14:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.req=" & Titre_DataCard1.Required
            Width: =460
            X: =900
            Y: =206
      - fp15:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.valid=" & Titre_DataCard1.Valid
            Width: =460
            X: =900
            Y: =220
      - fp16:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.err=" & Titre_DataCard1.Error
            Width: =460
            X: =900
            Y: =234
      - fp17:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.dm=" & Text(Titre_DataCard1.DisplayMode)
            Width: =460
            X: =900
            Y: =248
      - fp18:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.val=" & DataCardValue3.Text
            Width: =460
            X: =900
            Y: =262
      - fp19:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.errmsg=" & ErrorMessage2.Text
            Width: =460
            X: =900
            Y: =276
      - fp20:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.errvis=" & ErrorMessage2.Visible
            Width: =460
            X: =900
            Y: =290
      - fp21:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.star=" & StarVisible2.Visible
            Width: =460
            X: =900
            Y: =304
      - fp22:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.inputdm=" & Text(DataCardValue3.DisplayMode)
            Width: =460
            X: =900
            Y: =318
      - fp23:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="p.cbdm=" & Text(DataCardValue1.DisplayMode)
            Width: =460
            X: =900
            Y: =332
      - fp24:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="ev=" & Concat(colFs, e & ":" & mode & ":" & ls, " ")
            Width: =460
            X: =900
            Y: =346
      - fp25:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="item=" & gItem.Titre
            Width: =460
            X: =900
            Y: =360
      - bNew:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =NewForm(Form1)
            Size: =10
            Text: ="NewForm"
            Width: =95
            X: =700
            Y: =400
      - bEdit:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =EditForm(Form1)
            Size: =10
            Text: ="EditForm"
            Width: =95
            X: =800
            Y: =400
      - bView:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =ViewForm(Form1)
            Size: =10
            Text: ="ViewForm"
            Width: =95
            X: =700
            Y: =440
      - bSubmit:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =SubmitForm(Form1)
            Size: =10
            Text: ="SubmitForm"
            Width: =95
            X: =800
            Y: =440
      - bReset:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =ResetForm(Form1)
            Size: =10
            Text: ="ResetForm"
            Width: =95
            X: =700
            Y: =480
      - bItem:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Set(gItem, First('Tâches pp'))
            Size: =10
            Text: ="Item=First"
            Width: =95
            X: =800
            Y: =480
      - bCols1:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Set(gCols, 1)
            Size: =10
            Text: ="Cols 1"
            Width: =95
            X: =700
            Y: =520
      - bCols2:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Set(gCols, 2)
            Size: =10
            Text: ="Cols 2"
            Width: =95
            X: =800
            Y: =520
      - bClr:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Clear(colFs)
            Size: =10
            Text: ="Vider ev"
            Width: =95
            X: =700
            Y: =560
      - bFp:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Copy(fp0.Text & " | " & fp1.Text & " | " & fp2.Text & " | " & fp3.Text & " | " & fp4.Text & " | " & fp5.Text & " | " & fp6.Text & " | " & fp7.Text & " | " & fp8.Text & " | " & fp9.Text & " | " & fp10.Text & " | " & fp11.Text & " | " & fp12.Text & " | " & fp13.Text & " | " & fp14.Text & " | " & fp15.Text & " | " & fp16.Text & " | " & fp17.Text & " | " & fp18.Text & " | " & fp19.Text & " | " & fp20.Text & " | " & fp21.Text & " | " & fp22.Text & " | " & fp23.Text & " | " & fp24.Text & " | " & fp25.Text
            Size: =10
            Text: ="FP"
            Width: =95
            X: =800
            Y: =560
```

### Screen12 : Classiques restants

```yaml
Screens:
  Screen12:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - cDD:
          Control: Classic/DropDown@2.3.1
          Properties:
            Items: =["a", "b", "c"]
            Items.Value: =Value
            OnChange: =Set(nDD, nDD + 1)
            X: =10
            Y: =10
      - cCB:
          Control: Classic/CheckBox@2.1.0
          Properties:
            OnCheck: =Set(nCBon, nCBon + 1)
            OnUncheck: =Set(nCBoff, nCBoff + 1)
            X: =10
            Y: =60
      - cTG:
          Control: Classic/Toggle@2.1.0
          Properties:
            OnChange: =Set(nTG, nTG + 1)
            OnCheck: =Set(nTGon, nTGon + 1)
            OnUncheck: =Set(nTGoff, nTGoff + 1)
            X: =10
            Y: =110
      - cRD:
          Control: Classic/Radio@2.3.0
          Properties:
            Items: =["x", "y", "z"]
            Items.Value: =Value
            OnChange: =Set(nRD, nRD + 1)
            X: =10
            Y: =160
      - cSL:
          Control: Classic/Slider@2.1.0
          Properties:
            OnChange: =Set(nSL, nSL + 1)
            X: =10
            Y: =290
      - cDP:
          Control: Classic/DatePicker@2.6.0
          Properties:
            OnChange: =Set(nDP, nDP + 1)
            X: =10
            Y: =350
      - cCMB:
          Control: Classic/ComboBox@2.4.0
          Properties:
            Items: =["p", "q", "r"]
            OnChange: =Set(nCMB, nCMB + 1)
            X: =10
            Y: =410
      - cRT:
          Control: Rating@2.1.0
          Properties:
            OnChange: =Set(nRT, nRT + 1)
            X: =350
            Y: =10
      - cLB:
          Control: ListBox@2.2.0
          Properties:
            Items: =["l1", "l2", "l3"]
            Items.Value: =Value
            OnChange: =Set(nLB, nLB + 1)
            X: =350
            Y: =60
      - cTM:
          Control: Timer@2.1.0
          Properties:
            OnTimerEnd: =Set(nTMe, nTMe + 1)
            OnTimerStart: =Set(nTMs, nTMs + 1)
            X: =350
            Y: =200
      - cHT:
          Control: HtmlViewer@2.1.0
          Properties:
            HtmlText: ="<p>par <b>gras</b> <i>it</i> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png' width='40'>"
            X: =350
            Y: =260
      - cCI:
          Control: Circle@2.3.0
          Properties:
            X: =700
            Y: =10
      - cAR:
          Control: Arrow@2.3.0
          Properties:
            X: =700
            Y: =120
      - lc0:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="DD " & "sel=" & cDD.Selected.Value & " st=" & cDD.SelectedText.Value & " n=" & nDD & " w=" & cDD.Width & " h=" & cDD.Height & " sz=" & cDD.Size
            Width: =660
            X: =700
            Y: =250
      - lc1:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CB " & "val=" & cCB.Value & " txt=" & cCB.Text & " n=" & nCBon & "/" & nCBoff & " w=" & cCB.Width & " h=" & cCB.Height & " cs=" & cCB.CheckboxSize & " sz=" & cCB.Size
            Width: =660
            X: =700
            Y: =278
      - lc2:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="TG " & "val=" & cTG.Value & " tt=" & cTG.TrueText & " ft=" & cTG.FalseText & " n=" & nTG & "/" & nTGon & "/" & nTGoff & " w=" & cTG.Width & " h=" & cTG.Height & " sv=" & cTG.ShowLabel
            Width: =660
            X: =700
            Y: =306
      - lc3:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="RD " & "sel=" & cRD.Selected.Value & " def=" & cRD.Default & " lay=" & Text(cRD.Layout) & " rs=" & cRD.RadioSize & " n=" & nRD & " w=" & cRD.Width & " h=" & cRD.Height & " sz=" & cRD.Size
            Width: =660
            X: =700
            Y: =334
      - lc4:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="SL " & "val=" & cSL.Value & " min=" & cSL.Min & " max=" & cSL.Max & " lay=" & Text(cSL.Layout) & " sv=" & cSL.ShowValue & " n=" & nSL & " w=" & cSL.Width & " h=" & cSL.Height
            Width: =660
            X: =700
            Y: =362
      - lc5:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="DP " & "sd=" & cDP.SelectedDate & " fmt=" & cDP.Format & " ie=" & cDP.IsEditable & " n=" & nDP & " w=" & cDP.Width & " h=" & cDP.Height
            Width: =660
            X: =700
            Y: =390
      - lc6:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CMB " & "sel=" & cCMB.Selected.Value & " n2=" & CountRows(cCMB.SelectedItems) & " n=" & nCMB & " w=" & cCMB.Width & " h=" & cCMB.Height
            Width: =660
            X: =700
            Y: =418
      - lc7:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="RT " & "val=" & cRT.Value & " max=" & cRT.Max & " def=" & cRT.Default & " n=" & nRT & " w=" & cRT.Width & " h=" & cRT.Height
            Width: =660
            X: =700
            Y: =446
      - lc8:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="LB " & "sel=" & cLB.Selected.Value & " n2=" & CountRows(cLB.SelectedItems) & " sm=" & cLB.SelectMultiple & " n=" & nLB & " w=" & cLB.Width & " h=" & cLB.Height
            Width: =660
            X: =700
            Y: =474
      - lc9:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="TM " & "val=" & cTM.Value & " dur=" & cTM.Duration & " rep=" & cTM.Repeat & " as=" & cTM.AutoStart & " ap=" & cTM.AutoPause & " txt=" & cTM.Text & " s/e=" & nTMs & "/" & nTMe & " w=" & cTM.Width & " h=" & cTM.Height
            Width: =660
            X: =700
            Y: =502
      - lc10:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="HT " & "w=" & cHT.Width & " h=" & cHT.Height & " sz=" & cHT.Size
            Width: =660
            X: =700
            Y: =530
      - lc11:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CI " & "w=" & cCI.Width & " h=" & cCI.Height & " fill=" & JSON(cCI.Fill)
            Width: =660
            X: =700
            Y: =558
      - lc12:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="AR " & "w=" & cAR.Width & " h=" & cAR.Height & " fill=" & JSON(cAR.Fill)
            Width: =660
            X: =700
            Y: =586
```

### Screen14 : DataTable et ModernDataGrid

```yaml
Screens:
  Screen14:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - dtA:
          Control: DataTable@1.0.3
          Properties:
            Height: =300
            Items: |-
              =ForAll(Sequence(30), {n: Value, t: "Ligne " & Value, d: Date(2026, 1, Value)})
            Width: =600
            X: =10
            Y: =10
          Children:
            - dtCn:
                Control: DataTableColumn@1.0.1
                Variant: Number
                Properties:
                  FieldDisplayName: ="N"
                  FieldName: ="n"
                  Text: =ThisItem.n
            - dtCt:
                Control: DataTableColumn@1.0.1
                Variant: Textual
                Properties:
                  FieldDisplayName: ="Texte"
                  FieldName: ="t"
                  Text: =ThisItem.t
            - dtCd:
                Control: DataTableColumn@1.0.1
                Variant: DateTime
                Properties:
                  FieldDisplayName: ="Date"
                  FieldName: ="d"
                  Text: =ThisItem.d
      - mdg:
          Control: ModernDataGrid@1.8.0
          Properties:
            Height: =300
            Items: |-
              =ForAll(Sequence(30), {n: Value, t: "Ligne " & Value, d: Date(2026, 1, Value)})
            OnChange: =Set(nMdg, nMdg + 1)
            Width: =700
            X: =640
            Y: =10
          Children:
            - mdgCn:
                Control: ModernDataGridColumn@1.2.0
                Variant: Number
                Properties:
                  FieldDisplayName: ="N"
                  FieldName: ="n"
                  FieldVariantName: ="%DATACARD_FIELD_VARIANT_NAME.ID%"
                  Value: =%QUALIFIED_DATACARD_FIELD_VALUE.ID%
            - mdgCt:
                Control: ModernDataGridColumn@1.2.0
                Variant: Textual
                Properties:
                  FieldDisplayName: ="Texte"
                  FieldName: ="t"
                  FieldVariantName: ="%DATACARD_FIELD_VARIANT_NAME.ID%"
                  Text: =%QUALIFIED_DATACARD_FIELD_VALUE.ID%
            - mdgCd:
                Control: ModernDataGridColumn@1.2.0
                Variant: DateTime
                Properties:
                  FieldDisplayName: ="Date"
                  FieldName: ="d"
                  FieldVariantName: ="%DATACARD_FIELD_VARIANT_NAME.ID%"
                  Text: =Text(%QUALIFIED_DATACARD_FIELD_VALUE.ID%,%DateTimeFormat.RESERVED%.LongDateTime)
      - ld0:
          Control: Label@2.5.1
          Properties:
            Height: =26
            Size: =8
            Text: ="DT sel=" & dtA.Selected.n & " hf=" & JSON(dtA.HeadingFill) & " hc=" & JSON(dtA.HeadingColor) & " hs=" & dtA.HeadingSize & " hfw=" & Text(dtA.HeadingFontWeight) & " sf=" & JSON(dtA.SelectedFill) & " sc=" & JSON(dtA.SelectedColor) & " hov=" & JSON(dtA.HoverFill) & " fill=" & JSON(dtA.Fill) & " c=" & JSON(dtA.Color) & " sz=" & dtA.Size & " nd=" & dtA.NoDataText
            Width: =1300
            X: =10
            Y: =600
      - ld1:
          Control: Label@2.5.1
          Properties:
            Height: =26
            Size: =8
            Text: |-
              ="DT cols n: w=" & dtCn.Width & " aw=" & dtCn.AutoWidth & " ord=" & dtCn.Order & " | t: w=" & dtCt.Width & " aw=" & dtCt.AutoWidth & " ord=" & dtCt.Order & " | d: w=" & dtCd.Width & " aw=" & dtCd.AutoWidth & " ord=" & dtCd.Order
            Width: =1300
            X: =10
            Y: =626
      - ld2:
          Control: Label@2.5.1
          Properties:
            Height: =26
            Size: =8
            Text: ="MDG sel=" & mdg.Selected.n & " nsel=" & CountRows(mdg.SelectedItems) & " search=" & mdg.SearchText & " n=" & nMdg & " sz=" & mdg.Size & " c=" & JSON(mdg.Color) & " | cols w=" & mdgCn.Width & "/" & mdgCt.Width & "/" & mdgCd.Width
            Width: =1300
            X: =10
            Y: =652
```

### Screen15 : Lookup, Attachments, AddMedia

```yaml
- lkp:
    Control: Lookup
    Properties:
      DataSource: =Contacts
      DisplayFields: =1
      X: =20
      Y: =20
- att:
    Control: Attachments
    Properties:
      X: =20
      Y: =120
      Height: =200
- am:
    Control: AddMedia
    Properties:
      X: =640
      Y: =20
      Height: =200
- lblAt:
    Control: Label
    Properties:
      Text: |-
        ="AT h=" & att.Height & " w=" & att.Width & " max=" & att.MaxAttachments & " n=" & CountRows(att.Attachments) & " add=" & att.AddAttachmentText & " none=" & att.NoAttachmentsText & " maxtxt=" & att.MaxAttachmentsText
      X: =20
      Y: =380
      Width: =1200
- lblAm:
    Control: Label
    Properties:
      Text: |-
        ="AM h=" & am.Height & " w=" & am.Width & " txt=" & am.Text & " fn=" & am.FileName & " media=" & Text(am.Media) & " err=" & am.Error & " chg=" & am.ChangePictureText
      X: =20
      Y: =420
      Width: =1200
- lkA:
    Control: Label
    Properties:
      Text: |-
        ="LKa h=" & lkp.Height & " w=" & lkp.Width & " valid=" & lkp.Valid & " dm=" & lkp.DisplayMode
      X: =20
      Y: =460
      Width: =1200
- lkB:
    Control: Label
    Properties:
      Text: |-
        ="LKb n=" & CountRows(lkp.Items)
      X: =20
      Y: =500
      Width: =1200
```


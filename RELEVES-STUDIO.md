# Relevés Power Apps Studio

Fichier en cours de consommation : une section traitée est documentée dans `canvas/docs/support.md` (comportement + limites) puis effacée d'ici ; ce qui reste est la spec des items à venir.

- **Date** : 2026-11-12
- **Environnement** : gd-dev « Développement » (`https://dev-gd.crm12.dynamics.com`)
- **App** : « Relevés » (canvas, tablette 1366×768, fr-FR), un écran par lot ; « Contrôles et thèmes modernes » désactivé (Paramètres → Mises à jour), sauf mention contraire
- **Lecture** : bouton `Copy(JSON(…))` en aperçu Studio, puis lecture du presse-papiers ; YAML lu par clic droit sur l'écran → Copier
- **Collage** : YAML écrit dans le presse-papiers, puis clic droit sur le canevas, Échap, clic, `Ctrl+V`

Verdicts : ✅ confirmée · ❌ contredite · ➕ comportement nouveau · ⛔ non relevé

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

## Données de test laissées sur gd-dev

Aucune. Les lignes `RS-photo` (`Projets pp`), `RS-form` (`Tâches pp`) et `RS-lk` ont été supprimées (compte relu à 0 par `Copy`). L'association N-N Essai `Enfant` ↔ `Grondin` a été retirée puis rétablie.

## Annexe : YAML des écrans de relevé

App « Relevés » (gd-dev), un écran par lot, obtenus par « Copier » sur l'écran dans l'arborescence. Screen13 (icônes) est généré : un Classic/Icon 64×64 par valeur de l'énumération Icon (180, liste dans canvas/reference/controls.json), nommé ic<Nom>, X: =10 + (i % 18) * 75, Y: =10 + floor(i / 18) * 70.

À coller par blocs : voir la méthode d'en-tête (YAML dans le presse-papiers, clic droit sur le canevas, Échap, clic, Ctrl+V).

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


# Relevés — manques de parité

Fiche de relevés tirée de [manques-parite.md](manques-parite.md). Mission : observer Power Apps (player publié, Studio pour les refus de compilation), **sans toucher au code**. Méthode et pièges : [.releves/studio.md](.releves/studio.md) (Studio, collage YAML, rapport) et [.releves/dom.md](.releves/dom.md) (JS dans l'iframe du player).

## Déroulé

1. **Passe rapide** (un agent) : chaque item est monté et observé au player. Le résultat va dans `RAPPORT-RELEVES.md`, mêmes sections et mêmes numéros : valeur ou comportement observé, comment, verdict (✅ hypothèse confirmée, ❌ contredite, ➕ nouveau, ⛔ non relevé et pourquoi).
2. Ce qui demande une mesure fine du DOM (tailles, couleurs, états, attributs ARIA) part dans `RELEVES-DOM.md`, **mêmes sections et mêmes numéros**, avec l'écran et le contrôle déjà posés. Les items marqués **DOM** y vont d'office une fois le contrôle posé.
3. **Passe DOM** (un agent spécialisé) : mesure ce qui est dans `RELEVES-DOM.md`, résultats dans `RAPPORT-RELEVES-DOM.md`.

Hypothèse = ce que fait le runtime aujourd'hui. Ne jamais deviner une valeur.

## Environnement

- gd-dev (`https://dev-gd.crm12.dynamics.com`, tables `pptst_`) ; SharePoint, SQL Server, Excel sur GOULWEN-DEV (`https://syd-sandbox-gd.crm12.dynamics.com`, solution `PPRuntimeTests`). Jamais ailleurs.
- App « Relevés » (bac à sable, modifiable librement) : un écran par section (`scrR1` … `scrR6`), contrôles préfixés par le numéro de l'item (`r1_3_…`). Tablette 1366×768, fr-FR, thème Power Apps.

## 1. Fonctions, formulaires, données

Table `Projets pp` (gd-dev) ; un formulaire `EditForm` sur cette table.

1. **`Notify`** : bandeau de `Notify("texte")`, puis avec `NotificationType.Error`, `.Warning`, `.Success`, et un délai (`Notify("t", NotificationType.Information, 2000)`). Lire : position, durée, empilement de deux appels, bouton de fermeture. **DOM** pour le look.
2. **`Validate`, ordre en forme record** : `Set(v, {pptst_priorite: 99, pptst_nom: Blank()}); Validate('Projets pp', Defaults('Projets pp'), v)`. Hypothèse : ordre des noms logiques (`pptst_nom` d'abord → « Le champ « pptst_nom » est obligatoire. »). Refaire avec une formule (`If(true, {…})`).
3. **`NewForm` / `ViewForm` après une erreur** : `SubmitForm` en échec (champ requis vide), puis `NewForm(frm)` ; lire `frm.Error`, `frm.ErrorKind`, `Error` des cartes. Idem avec `ViewForm`. Hypothèse : l'erreur reste, comme après `EditForm`.
4. **`Valid` avec une valeur hors contrainte** : `pptst_priorite` à 99 (plage 0 à 20) dans le formulaire ; lire `frm.Valid` et `Error` de la carte. Hypothèse : erreur de carte, `Valid` vrai.
5. **`Patch` upsert, propriétaire** : `Patch('Projets pp', ligneDUnAutreUtilisateur, {…})` où la ligne d'origine appartient à un autre utilisateur ; lire `Owner` de la ligne écrite.
6. **Collection, `MinValue`/`MaxValue`** : `Collect` dans une collection copiée d'une table (`ClearCollect(c, 'Projets pp'); Patch(c, First(c), {pptst_priorite: 99})`) ; erreur ou non, message.

## 2. Clavier et listes des classiques

Écran avec `ListBox`, `Classic/DropDown`, `Classic/DatePicker`, `Classic/ComboBox` sur une liste de 10 textes.

1. **`ListBox`** : flèches, Espace, Entrée, Origine/Fin au clavier ; ce qui change (`Selected`, `OnChange`, focus visible). **DOM** : hauteur des lignes.
2. **`Classic/DropDown`** : ouverture au clavier (Entrée, Espace, Alt+bas), flèches volet fermé et ouvert, Échap ; `OnChange` à chaque flèche ou à la validation. **DOM** : `aria-activedescendant`, bordure du volet, chevron, hauteur des lignes.
3. **`Classic/DatePicker`** : `IsEditable` vrai (saisie, formats acceptés), `Format` `LongDate` et un format personnalisé, `DateTimeZone` `UTC` vs `Local` (valeur de `SelectedDate`), jour courant dans la grille, clavier dans la grille. **DOM** : largeur de l'icône, liste des années, nom accessible complet.
4. **`Classic/ComboBox`** : `SelectMultiple` faux (le choix remplace-t-il ? le volet se ferme-t-il ?), `Selected` en choix multiple (première ou dernière choisie ?), `Items` vide (volet, message), deux `DisplayFields` (affichage), clavier dans le volet. **DOM** : survol et appui.

## 3. Rendu des classiques

1. **`Toggle`** : `Default` = `true` avec `DisplayMode.Disabled` ; puis `Default` changé par une variable en `Disabled`. Lire `Value` et le rendu. **DOM** : couleur d'appui de la piste (`PressedFill` ?).
2. **`Rating`** : `ShowValue` vrai, rendu de la valeur. **DOM**.
3. **`Timer`** : région live « Dernier état du minuteur » (texte, `aria-live`, quand elle change). **DOM**.
4. **`Attachments`** (formulaire sur une table avec pièces jointes) : `Items` lu (pièces existantes affichées ?), icône selon le type (pdf, docx, image). **DOM** : écart icône → nom, rouge de la ligne d'erreur, focus.
5. **`AddMedia`** : `Error` (quand, texte), `UseMobileCamera` sur le web. **DOM** : ajustement de l'image.
6. **Survol et appui** de `Lookup`, `Attachments`, `AddMedia`, `Slider` (piste et poignée). **DOM**.
7. **`DataTable`** : texte de la ligne sélectionnée avec `SelectedColor` rouge et `Color` bleu (lequel gagne ? ou `rgb(36,36,36)` fixe ?) ; `AutoWidth` d'une colonne. **DOM**.
8. **`DataGrid`** : largeurs à l'exécution après redimensionnement du contrôle ; poignée de redimensionnement des colonnes. **DOM**.
9. **Supposés** : `Classic/Icon` avec `Color` non défaut ; `HtmlViewer` en `Disabled` ; `Circle`/`Arrow` `BackArrow`, `BorderStyle` tirets et pointillés ; `Classic/Slider` `Layout` vertical ; `ShowNavigation` d'une galerie. **DOM**.

## 4. Modernes et conteneurs

1. **Refus de Studio** : `ModernDropdown`, `ModernCombobox`, `ModernRadio`, `ModernTabList` avec un défaut hors schéma (`DefaultSelectedItems` d'un autre type) et une fonction interdite (`Set` dans une propriété de données) ; message exact de Studio.
2. **`ModernCombobox`** : bouton ✕ d'effacement (quand il paraît, ce qu'il déclenche : `OnChange`, valeur). **DOM**.
3. **`ModernNumberInput`** : champ vidé puis blur ; lire `Value` (blank ? 0 ? ancienne valeur ?) et `OnChange`.
4. **`ModernDatePicker`** : saisie `15032025` puis blur (date obtenue ?) ; `Format` `Short` et `YearMonth` (texte affiché).
5. **`ModernButton`** : `Icon` et `Layout` (icône avant, après, seule). **DOM**.
6. **`ModernCard`** : `Image`, `HeaderImage`. **DOM**.
7. **`ModernInformationButton`** : composant et look. **DOM**.
8. **`Header`** : `Logo`, `UserImage`, `IsLogoVisible`, `Style`, marges. **DOM**.
9. **`Toolbar`** : `Items` (une table d'actions), ce qui s'affiche et ce qu'un clic déclenche.
10. **`FluidGrid`** : arrêt de tabulation ou non, anneau de focus (`FocusedBorderThickness`).
11. **`GroupContainer`** : ombres `Semibold`, `Bold`, `ExtraBold` ; enfant masqué (`Visible` faux) dans un conteneur auto : place gardée ou non. **DOM**.
12. **`AutoHeight`** : dans un conteneur auto et une grille ; marges de `ModernLink` et `InteractiveText`. **DOM**.
13. **Focus** : noms accessibles calculés des modernes ; `SetFocus` sur un conteneur.
14. **`ModernDataGrid`** : colonnes hors `Text`/`Value`. **DOM**.

## 5. Données et délégation

`Projets pp` sur gd-dev (1, 2, 6), SharePoint, SQL Server et Excel sur GOULWEN-DEV (3 à 5) ; `Monitor` pour les requêtes.

1. **Tri sur un choix** : `Sort('Projets pp', Statut)` ; requête envoyée (`$orderby` ?) et ordre obtenu (valeur ou libellé).
2. **`in` sur un choix multiple** : `Filter('Projets pp', "A" in Tags.Value)` (ou la forme que Studio accepte) ; délégué ou non (requête, avertissement de Studio).
3. **Pages d'une galerie** sur SQL Server et Excel : requêtes successives au défilement (`$top`, `@odata.nextLink`, `$skip` ?).
4. **Excel** : cellule de date illisible ; valeur lue et erreur (`Errors`, bandeau).
5. **SharePoint** : `Choices` d'une colonne de liste vide ; pièces jointes (type de la colonne) ; écriture d'une personne et d'une image invalides (erreur, message).
6. **`CountRows` > 50 000 lignes** (si une table de cette taille existe ; sinon ⛔) : valeur affichée.

## 6. Transitions

1. **`ScreenTransition`** : `Navigate(écran, ScreenTransition.Fade)`, `Cover`, `UnCover`, `CoverRight`, `UnCoverRight` ; durée et mouvement. **DOM** (capture ou styles pendant l'animation).
2. **`Transition` d'une galerie** : `Push`, `Pop` au survol et au clic d'une ligne. **DOM**.
3. **Image externe en cours de téléchargement** : mesures du contrôle `Image` avant la fin du chargement. **DOM**.

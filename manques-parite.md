# Manques de parité du runtime canvas

Relevé des limites de [support.md](canvas/docs/fr/support.md), au 17/11/2026. Un item = un écart avec Power Apps à combler. Hors de ce fichier : les écarts assumés (décrits dans `support.md`) et les contrôles absents ([ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)). Les points seulement supposés (non relevés) sont à part, en fin de fichier.

## Moteur et app

- `ScreenTransition` ignoré (ni moteur, ni protocole, ni front).

## Fonctions

- Sans équivalent local, à trancher : `PDF`, `ReadNFC`, `ShowHostInfo`, `AI*`, `Dataverse.Unmask`.
- `Notify` non affiché dans le front (bandeau du player à relever).
- `Print` imprime toute la page de dev, pas seulement l'écran de l'app.
- `SaveData` : plafond de 1 Mo du player web non appliqué (comportement au-delà non relevé).
- `Validate` (forme record) : changements en variable ou en formule vérifiés dans l'ordre des noms (ordre de Studio dans ce cas non relevé).
- `Validate` sur une ligne existante : pas le « Le champ « Id » est obligatoire. » de Studio.

## Formulaires

- `NewForm`/`ViewForm` gardent l'erreur comme `EditForm` (non relevé).
- Valeur hors contrainte : erreur de carte, mais le formulaire reste `Valid`.

## Galeries

- Sélection après deux suppressions sans lecture entre elles : calculée sur la position d'avant la première.
- Player : après rechargement, le compteur d'une galerie non triée retombe à 200 (cause inconnue) ; runtime : 100.
- Défilement après rechargement (retour en haut, saut vers ~200) non reproduit.
- `Transition` non rendu.

## Tables et données

- Tables en mémoire : seules la longueur maximale, les colonnes requises et la clé d'`Update` sont vérifiées (pas `MinValue`/`MaxValue`).
- Sources hors Dataverse, SharePoint, SQL Server, Excel, connecteurs WADL : noms connus, non typés.
- `Patch` upsert : propriétaire d'une ligne d'origine appartenant à un autre utilisateur non relevé.
- SharePoint : pièces jointes non typées ; `Choices` d'une colonne de liste vide ; personne et image écrites sans vérification.
- Excel : date illisible lue vide (erreur dans Studio).

## Délégation

- `CountRows` d'une table > 50 000 lignes : erreur (Power Apps lit un nombre approché en cache).
- Évalués sur les lignes en cache au lieu d'être délégués : `ShowColumns`/`AddColumns` sur une requête déléguée, tri sur un choix, `in` sur un choix multiple, condition sur une colonne N-N.

## Connecteurs

- Opérations à corps binaire (envoi de photo…) absentes.

## Rendu des contrôles

- `Classic/Toggle` : `Default` appliqué même en `Disabled` ; pas de `PressedFill` propre.
- `Rating` : `ShowValue` non rendu.
- `ListBox` : clavier (flèches, Espace) non rendu.
- `Classic/DropDown` : `aria-activedescendant` et clavier non rendus.
- `Classic/DatePicker` : `IsEditable`, `Format` autre que `ShortDate`, `DateTimeZone`, jour courant, clavier dans la grille.
- `Classic/ComboBox` : `SelectMultiple` faux, liste vide, clavier, survol et appui non rendus ; un seul `DisplayFields` affiché.
- `Attachments` : `Items` non lu, pièces limitées à la session ; une seule icône (image).
- `AddMedia` : `Error`, `UseMobileCamera` non rendus.
- `Lookup`, `Attachments`, `AddMedia`, `Slider` : pas d'état de survol ni d'appui.
- `Timer` : région live « Dernier état du minuteur » absente.
- `ModernButton` : `Icon`, `Layout` non rendus.
- `ModernDropdown`/`Combobox`/`Radio`/`TabList` : défaut hors schéma ou fonction interdite évalués (Studio refuse à la compilation).
- `ModernCombobox` : bouton ✕ d'effacement absent.
- `ModernNumberInput` : champ effacé envoyé en blank (à vérifier contre le player).
- `ModernDatePicker` : chiffres sans séparateur (`15032025`) refusés, le player les garde.
- `ModernCard` : `Image`, `HeaderImage` non rendus.
- `ModernInformationButton` : pas de composant Fluent, bouton subtil.
- `Header` : `Logo`, `UserImage`, `IsLogoVisible`, `Style`, marges non rendus.
- `Toolbar` : `Items` non lu.
- `FluidGrid` : pas un arrêt de tabulation, `FocusedBorderThickness` sans effet.
- `GroupContainer` : ombres autres que `None` et `Light` non rendues.
- `DataGrid` : répartition `AutoWidth` à l'exécution non reproduite ; pas de poignée de redimensionnement.
- `DataTable` : `AutoWidth` sans effet ; texte de la ligne sélectionnée en `SelectedColor` (player : `rgb(36,36,36)`).

## Supposé, non relevé

- `GroupContainer` : enfant masqué sorti du calcul.
- `Classic/Icon` : suivi de `Color` autre que le défaut.
- `Classic/DropDown` : bordure du volet, chevron, hauteur des lignes.
- `ListBox` : hauteur des lignes.
- `Classic/DatePicker` : largeur de l'icône, lignes de la liste des années, nom accessible complet.
- `Classic/ComboBox` : `Selected` en choix multiple, comportement de `SelectMultiple` faux.
- `Attachments` : écart icône → nom, rouge de la ligne d'erreur, propriétés du focus.
- `AddMedia` : ajustement de l'image.
- `HtmlViewer` : `DisplayMode` Disabled.
- `Circle`/`Arrow` : `BackArrow`, tirets et pointillés de `BorderStyle`.
- `Classic/Slider` : `Layout` vertical.
- `ShowNavigation` des galeries : géométrie et look des boutons.
- Pages d'une galerie sur SQL Server et Excel : même protocole que SharePoint (`$top`, `@odata.nextLink`).
- `ModernDatePicker` : `Short`, `YearMonth`.
- `ModernDataGrid` : variantes de colonnes hors `Text`/`Value`.
- `AutoHeight` dans un conteneur auto ou grille.
- `AutoHeight` de `ModernLink` et `InteractiveText` : marges autour du texte.
- Image externe en cours de téléchargement : mesures au player.
- Focus : noms calculés des modernes, `SetFocus` sur un conteneur, zoom `Ctrl`+`+`/`-`, tout l'aperçu de Studio.

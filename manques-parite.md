# Manques de parité du runtime canvas

Relevé des limites de [support.md](canvas/docs/fr/support.md), au 17/11/2026. Un item = un écart avec Power Apps à combler. Hors de ce fichier : les écarts assumés (décrits dans `support.md`) et les contrôles absents ([ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)). Les points seulement supposés (non relevés) sont à part, en fin de fichier.

## Tables et données

- Tables en mémoire : seules la longueur maximale, les colonnes requises et la clé d'`Update` sont vérifiées (pas `MinValue`/`MaxValue`).
- SharePoint : pièces jointes non typées ; `Choices` d'une colonne de liste vide ; personne et image écrites sans vérification.
- Excel : date illisible lue vide (erreur dans Studio).

## Connecteurs

- Opérations à corps binaire (envoi de photo…) absentes.

## Rendu des contrôles

- `Classic/Toggle` : pas de `PressedFill` propre.
- `Classic/DatePicker` : `IsEditable`, `Format` autre que `ShortDate`, `DateTimeZone`, jour courant, clavier dans la grille.
- `Classic/ComboBox` : `SelectMultiple` faux, liste vide, clavier, survol et appui non rendus.
- `Attachments` : `Items` non lu, pièces limitées à la session.
- `AddMedia` : `Error`, `UseMobileCamera` non rendus.
- `Lookup`, `Attachments`, `AddMedia` : pas d'état de survol ni d'appui.
- `ModernCard` : images d'exemple par défaut (`SampleCardImage`, `SampleCardHeaderImage`) non rendues.
- `Header` : logo d'exemple du player (sans `Logo`) non rendu.
- `ModernDropdown`/`Combobox`/`Radio`/`TabList` : défaut hors schéma ou fonction interdite évalués (Studio refuse à la compilation).
- `ModernDatePicker` : texte refusé (`15032025`) restauré, le player le garde et Entrée y prend la date du jour (champ de Fluent à réécrire).
- `Toolbar` : `Padding`, `Font*` non rendus.
- Catalogue : défauts de `Size` des modernes faux (24 ou 26 à l'extraction ; `ModernTextInput`, `ModernNumberInput`, `ModernDropdown`, `ModernCombobox`, `ModernDatePicker`, `ModernCheckbox`, `ModernToggle`, `ModernRadio`, `ModernText`, `ModernTabList`…) : relever la taille réelle de chacun et corriger (déjà fait : `ModernButton` 14, `ModernLink` 15). À traiter en dernier.
- `DataGrid` : répartition `AutoWidth` à l'exécution non reproduite.
- `ModernDataGrid` : `dateTimeColumn` montre son `Text` (le player met la date à son format).
- `Classic/DatePicker` : année choisie dans notre liste, pas dans la liste déroulante « Year » (1970 à 2050) du player.

## Supposé, non relevé

- `Classic/ComboBox` : `Selected` en choix multiple, comportement de `SelectMultiple` faux.
- `Attachments` : propriétés du focus.
- `AddMedia` : ajustement de l'image.
- `ShowNavigation` des galeries : géométrie et look des boutons.
- Pages d'une galerie sur SQL Server et Excel : même protocole que SharePoint (`$top`, `@odata.nextLink`).
- `Header` : couleurs de `Style` `Light` et `Neutral`.
- `DataTable` : `AutoWidth` d'une colonne qui n'est pas la dernière.
- Image externe en cours de téléchargement : mesures au player.
- `ModernDatePicker` : nom accessible du champ et du bouton calendrier (placeholder, date).

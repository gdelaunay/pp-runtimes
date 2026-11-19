# Manques de parité du runtime canvas

Relevé des limites de [support.md](canvas/docs/fr/support.md), au 17/11/2026. Un item = un écart avec Power Apps à combler. Hors de ce fichier : les écarts assumés (décrits dans `support.md`) et les contrôles absents ([ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)). Les points seulement supposés (non relevés) sont à part, en fin de fichier.

## Tables et données

- SharePoint : pièces jointes non typées ; `Choices` d'une colonne de liste vide ; personne et image écrites sans vérification.

## Connecteurs

- Corps binaire (`UpdateMyPhoto`…) : envoi en direct non testé (le service de connecteurs accepte-t-il le corps et son `Content-Type` ?).

## Rendu des contrôles

- `Attachments` : pièces ajoutées limitées à la session (pas écrites dans la source à l'envoi du formulaire).
- Catalogue : défauts de `Size` des modernes faux (24 ou 26 à l'extraction ; `ModernTextInput`, `ModernNumberInput`, `ModernDropdown`, `ModernCombobox`, `ModernDatePicker`, `ModernCheckbox`, `ModernToggle`, `ModernRadio`, `ModernText`, `ModernTabList`…) : relever la taille réelle de chacun et corriger (déjà fait : `ModernButton` 14, `ModernLink` 15). À traiter en dernier.

- `DataGrid` : colonnes `AutoWidth` de `Width` différentes (parts égales ici, `Width` plus une part égale au player).

## Supposé, non relevé

- `Attachments` : propriétés du focus.
- `AddMedia` : ajustement de l'image.
- `ShowNavigation` des galeries : géométrie et look des boutons.
- Pages d'une galerie sur SQL Server et Excel : même protocole que SharePoint (`$top`, `@odata.nextLink`).
- `Header` : couleurs de `Style` `Light` et `Neutral`.
- `DataTable` : `AutoWidth` d'une colonne qui n'est pas la dernière.
- Image externe en cours de téléchargement : mesures au player.
- `Toolbar` : marges de `Padding` (celles de la Toolbar Fluent) et police des boutons (`Font*`).
- `ModernDataGrid` : format français de `dateTimeColumn` (déduit de l'anglais relevé).
- Messages de la source : plage `MinValue`/`MaxValue` dépassée à l'écriture d'une table, date Excel illisible (le runtime a ses propres textes).
- `Classic/ComboBox` : couleurs de survol et d'appui des lignes du volet.
- `ModernDatePicker` : nom accessible du champ et du bouton calendrier (placeholder, date).

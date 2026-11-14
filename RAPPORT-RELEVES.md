# RAPPORT-RELEVES — relevés par l'interface

App « Releves interface » (gd-dev, env « Développement »), tablette 1366×768, fr-FR. Player : `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/1c1c477f-997a-48ea-a87c-f1bddcc71bc9?tenantId=&hidenavbar=true&ecran=<écran>` (`App.StartScreen` lit le paramètre `ecran`).

## DatePicker (classique)
- Calendrier ouvert par l'icône. La liste des années s'ouvre au clic sur l'année de la **ligne de navigation** (sous l'en-tête bleu), pas sur l'année de l'en-tête.
- Liste : 1970 à 2050, ~20 années visibles, ascenseur à droite, année courante (2026) en surbrillance grise.
- Clavier dans la liste : `↑`/`↓` déplacent la sélection d'une année ; `Home` → 1970 ; `End` → 2050 ; `PageUp` depuis 2050 → 2031 (saut de 19) ; `Entrée` applique l'année (le calendrier passe à novembre 2031, l'en-tête reste sur 2026 jusqu'à « OK ») et ferme la liste.
- Sur le champ fermé, `Entrée` sur le bouton de l'année ferme tout le calendrier.

## DataGrid classique (déprécié)
- `Items: =Table()` → « Aucun élément à afficher ».
- `Items` non défini → « Cette table n'est connectée à aucunes données ».
- Collection sans champ coché → « Aucun élément à afficher ».
- Avec un champ (`Actif`, booléen) : en-tête bleu, lignes `true`/`false`, première ligne en bleu pâle, tableau large de 900.
- Les colonnes ne se règlent pas en YAML (code de colonne vide) ; le panneau « Champs » reste bloqué sur son spinner dès qu'on y coche un second champ ; vider `Items` supprime les colonnes. L'app publiée a donc `dgTest` sans colonne.

## ModernDataGrid, `SelectionFill`
- Thème Power Apps (défaut), valeurs lues dans le navigateur : ligne cochée `#ebf3fc`, case cochée `#136cba` (écart avec `Primary`, probablement une lecture au survol). Thème Rouge, pixel lu sur une capture (zone plate, fiable à ±2) : ligne cochée `#ffe8e8` ; case cochée rouge foncé, environ `#b92a30` (capture JPEG bruitée, à confirmer). Comparaison avec `Copy(JSON(App.Theme))` sous le thème Rouge : `Primary` = `#bd3133` (case cochée), `Lighter80` = `#ffe8e5` (ligne cochée, écart de 3 sur le bleu avec le pixel lu). Sous le thème Power Apps : `Primary` = `#0f6cbd`, `Lighter80` = `#ebf3fc`, identique à la ligne cochée lue. `SelectionFill` = `App.Theme.Colors.Lighter80` et case cochée = `Primary` sous les deux thèmes (pas le jaune `rgb(255,217,41)` relevé précédemment).
- Colonnes : en YAML, `Variant` est obligatoire (`Textual`, `Number`, `Boolean`…) et `Text` reste sur `%QUALIFIED_DATACARD_FIELD_VALUE.ID%` : à remplacer par `ThisItem.<champ>`. Les colonnes `Number` et `Boolean` exposent `Value` et non `Text` ; leurs cellules restent vides avec `ThisItem.…` posé sur `Value`.

## Attachments
- Vide : « Il n'y a aucun fichier joint. » puis « Joindre un fichier » (trombone) ; `nb=0`, `noms=` et `tailles=` vides.
- Après ajout de `ASSA.jpg` : ligne avec icône image, nom, « Non enregistré » en italique (petit, à droite du nom) et × à droite ; `nb=1`, `noms=ASSA.jpg`, `tailles=55`.
- Clic sur le × : la pièce disparaît sans confirmation, retour à l'état vide (`nb=0`), le focus passe sur « Joindre un fichier » (fond bleu, contour pointillé blanc) et la bordure du contrôle s'épaissit.

## AddMedia
- Vide : texte « Appuyer ou cliquer pour ajouter une image » centré ; `FileName` et `Media` vides.
- Avec image : le texte devient « Modifier l'image » (`ChangePictureText`), `FileName` = nom du fichier, `Media` = `appres://blobmanager/<id>/<n>` ; `<id>` reste le même et `<n>` augmente à chaque image choisie (`/1`, puis `/2`). Le contrôle n'affiche pas l'image.
- « Insérer > Ajouter une image » crée un groupe `AddMediaWithImage1` : `AddMediaButton1` (même contrôle `AddMedia`) et `UploadedImage1` (`Image`). Valeurs par défaut :
  - Groupe : X 444, Y 40, 328 × 246 ; `UploadedImage1.X` = `AddMediaButton1.X`, de même pour Y, Width, Height.
  - `UploadedImage1.Image` = `If(IsBlank(AddMediaButton1.Media); SampleImage; AddMediaButton1.Media)` ; position de l'image « Remplir », bordure 2, remplissage 0, `OnSelect` `false`.
  - `AddMediaButton1` : `Text` « Appuyer ou cliquer pour ajouter une image », `ChangePictureText` « Modifier l'image », `Align.Center`, `Fill` `RGBA(0; 120; 212; 1)`, `Color` blanc, `BorderStyle.None`, `BorderThickness` 2, `BorderColor` transparent, `FocusedBorderThickness` 4, `FocusedBorderColor` `Self.BorderColor`, `Font.'Segoe UI'`, `FontWeight.Semibold`, `DisabledColor` `RGBA(161; 159; 157; 1)`, `DisabledFill` `RGBA(242; 242; 241; 0)`, `UseMobileCamera` `false`, `OnChange` et `OnSelect` `false`. Le bouton est dessiné sur l'image (capture : texte blanc sur fond bleu).

## À faire
- **SelectionFill** : valeur numérique sous thème Power Apps et sous thème Rouge (relevé DOM). L'app est actuellement en thème Rouge, non publié.

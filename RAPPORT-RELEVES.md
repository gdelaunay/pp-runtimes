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
- Thème Power Apps (défaut) : ligne cochée = bleu très pâle ; thème Rouge : rose très pâle, case cochée rouge foncé. `SelectionFill` est donc une teinte très claire de la couleur principale du thème (pas le jaune `rgb(255,217,41)` relevé précédemment). Valeurs exactes non lues (captures seulement) : à mesurer en DOM pour désigner le slot.
- Colonnes : en YAML, `Variant` est obligatoire (`Textual`, `Number`, `Boolean`…) et `Text` reste sur `%QUALIFIED_DATACARD_FIELD_VALUE.ID%` : à remplacer par `ThisItem.<champ>`. Les colonnes `Number` et `Boolean` exposent `Value` et non `Text` ; leurs cellules restent vides avec `ThisItem.…` posé sur `Value`.

## Non fait (à toi)
- **Attachments** : ajout / suppression d'une pièce, « Non enregistré », effet du ×. Sélecteur de fichier natif, inaccessible à l'outil (l'iframe du player n'est pas visible). Labels de lecture déjà dans `scrAttachments` : `nb`, `noms`, `tailles`.
- **AddMedia** : « Modifier l'image » avec image chargée. Même blocage. Labels `FileName` et `Media` dans `scrAddMedia`.
- **SelectionFill** : valeur numérique sous thème Power Apps et sous thème Rouge (relevé DOM). L'app est actuellement en thème Rouge, non publié.

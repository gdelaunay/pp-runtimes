# RAPPORT-RELEVES — relevés par l'interface

App « Releves interface » (gd-dev, env « Développement »), tablette 1366×768, fr-FR. Player : `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/1c1c477f-997a-48ea-a87c-f1bddcc71bc9?tenantId=&hidenavbar=true&ecran=<écran>` (`App.StartScreen` lit le paramètre `ecran`).

## DataGrid classique (déprécié)
- `Items: =Table()` → « Aucun élément à afficher ».
- `Items` non défini → « Cette table n'est connectée à aucunes données ».
- Collection sans champ coché → « Aucun élément à afficher ».
- Avec un champ (`Actif`, booléen) : en-tête bleu, lignes `true`/`false`, première ligne en bleu pâle, tableau large de 900.
- Les colonnes ne se règlent pas en YAML (code de colonne vide) ; le panneau « Champs » reste bloqué sur son spinner dès qu'on y coche un second champ ; vider `Items` supprime les colonnes. Une colonne (`Actif`) a pu être cochée et publiée le 2026-11-14 (relevés DOM dans `RAPPORT-RELEVES-DOM.md`).

## ModernDataGrid
- Colonnes : en YAML, `Variant` est obligatoire (`Textual`, `Number`, `Boolean`…) et `Text` reste sur `%QUALIFIED_DATACARD_FIELD_VALUE.ID%` : à remplacer par `ThisItem.<champ>`. Les colonnes `Number` et `Boolean` exposent `Value` et non `Text` ; leurs cellules restent vides avec `ThisItem.…` posé sur `Value`.

## Attachments
- Après un clic sur le ×, le focus de « Joindre un fichier » se voit : fond bleu, contour pointillé blanc, et la bordure du contrôle s'épaissit (non reproduit).

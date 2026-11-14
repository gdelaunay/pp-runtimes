# RELEVES DOM — à relever par JS injecté dans l'iframe du player

`getComputedStyle`, `getBoundingClientRect`, attributs SVG.

## App
App « Releves interface » dans gd-dev (`https://dev-gd.crm12.dynamics.com`, jamais l'environnement de l'entreprise), tablette 1366×768, fr-FR, thème Power Apps, contrôles modernes. Un écran par contrôle (`scrDatePicker`, `scrAttachments`, `scrAddMedia`, `scrDataGrid`, `scrModernDataGrid`, `scrRadio`, `scrSlider`, `scrCircle`, `scrArrow`), contrôles préfixés (`dp`, `att`, `am`, `dg`, `mdg`, `rad`, `sld`, `cir`, `arr`). L'agent ne peut pas ajouter de contrôle : tout y est déjà.

Player : `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/1c1c477f-997a-48ea-a87c-f1bddcc71bc9?tenantId=&hidenavbar=true&ecran=<écran>` ; `App.StartScreen` lit le paramètre `ecran`. Après une publication, le player sert l'ancienne version au premier chargement : recharger, puis « Actualiser » si la bannière apparaît.

`scrModernDataGrid` a un bouton `btnTheme` qui copie `JSON(App.Theme)` dans le presse-papiers (`Get-Clipboard -Raw`). Les relevés d'interface sont dans `RAPPORT-RELEVES.md`.

## Reste à relever

- **`Radio`** : pas horizontal entre options (≈ 75–78) ; chercher la formule (positions des inputs).
- **`Slider`** : taille réelle de la poignée selon `HandleSize` (le défaut 24×24 est dans `RAPPORT-RELEVES-DOM.md`).
- **`Circle` / `Arrow`** : `viewBox` = W×H, `preserveAspectRatio` (meet/none), ellipse de bordure séparée du trait `BorderThickness` ; `Arrow` = cercle + polygone flèche (`fill` / `stroke` non relevés).
- **`Attachments`** : ligne de pièce relevée (38,5 ; icône 23×23 ; nom en bouton 17,33 px ; « Non enregistré » 13 px ; × 38,5×38,5 ; aria « Supprimer <nom> »). Reste à relire avec le modèle de données.
- **`DataGrid` classique** : colonnes, lignes, données.

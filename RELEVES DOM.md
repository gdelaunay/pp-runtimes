# RELEVES DOM — à relever par JS injecté dans l'iframe du player

`getComputedStyle`, `getBoundingClientRect`, attributs SVG. Nouvelle app vierge (construction dans `RELEVES.md`), tablette 1366×768, fr-FR.

Ordre : les relevés de `RELEVES.md` (interface) passent d'abord ; ils peuvent changer ce qu'il faut mesurer ici.

- **`Radio`** : pas horizontal entre options (≈ 75–78) ; chercher la formule (positions des inputs).
- **`Slider`** : taille réelle de la poignée selon `HandleSize` (le défaut 24×24 est dans `RAPPORT-RELEVES-DOM.md`).
- **`Circle` / `Arrow`** : `viewBox` = W×H, `preserveAspectRatio` (meet/none), ellipse de bordure séparée du trait `BorderThickness` ; `Arrow` = cercle + polygone flèche (`fill` / `stroke` non relevés).
- **`Attachments`** : ligne de pièce relevée (38,5 ; icône 23×23 ; nom en bouton 17,33 px ; « Non enregistré » 13 px ; × 38,5×38,5 ; aria « Supprimer <nom> »). Reste à relire avec le modèle de données.
- **`DataGrid` classique** : colonnes, lignes, données.
- **`ModernDataGrid`, `SelectionFill`** : couleur `rgb(255,217,41)` relevée ; croiser avec le thème pour trouver le slot.

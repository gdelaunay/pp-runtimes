# DELTA — reste à implémenter (runtime canvas)

> **Règle de lecture : tout ce qui n'est PAS cité dans ce fichier est déjà conforme** au player publié (app « Relevés », gd-dev, tablette 1366×768, fr-FR, thème classiques). Ne restent que les écarts non traités. Lire les couleurs dans les slots du thème (mapping propriété→partie), les tailles en formules.

## À mesurer ou décider (input nécessaire)
- **`ModernDataGrid`, fond des lignes cochées** : `SelectionFill` (jaune `rgb(255,217,41)`) ; le runtime laisse celui de Fluent (`brand`). Quel slot du thème ?
- **`Radio`, pas horizontal** entre options (≈ 75–78) : pas de formule relevée.
- **`Slider`, poignée par défaut 24×24** : contredit le catalogue (`HandleSize` 42).
- **`Circle` / `Arrow`** : SVG `viewBox` = W×H (`preserveAspectRatio` meet/none), bordure en ellipse séparée de trait `BorderThickness` ; `Arrow` = cercle + polygone flèche (couleurs non relevées).
- **`DatePicker`** : liste des années pilotée au clavier (look et comportement non relevés).
- **`Attachments`** : ligne de pièce (38,5 ; icône 23×23, nom en bouton 17,33 px, « Non enregistré » 13 px, × 38,5×38,5, aria « Supprimer <nom> ») ; modèle de données côté moteur non relevé.
- **`AddMedia`** : « Modifier l'image » avec image ; état `Media` / `FileName` côté moteur non relevé.
- **`DataGrid` classique (déprécié)** : colonnes, lignes, données ; messages « Aucun élément à afficher » (`Items` vide) vs « Cette table n'est connectée à aucunes données » ; ligne active `rgb(239,201,8)`, survol `rgb(255,217,41)`.

## À vérifier au navigateur
- **Appui tenu, pointeur sorti** : `:active` devrait persister en Chrome tant que le bouton est tenu ; non confirmé sur les contrôles à `.pp-hover` (seuls `Circle`/`Arrow` le gèrent en JS).

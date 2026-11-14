# DELTA — reste à implémenter (runtime canvas)

> **Règle de lecture : tout ce qui n'est PAS cité dans ce fichier est déjà conforme** au player publié (app « Relevés », gd-dev, tablette 1366×768, fr-FR, thème classiques). Ne restent que les écarts non traités. Lire les couleurs dans les slots du thème (mapping propriété→partie), les tailles en formules.

## `ModernDataGrid`
- **Fond des lignes cochées** : `SelectionFill` (jaune `rgb(255,217,41)`) ; le runtime laisse celui de Fluent (`brand`).
- **`Currency`** : le texte passe de « 12,5 » à « 12.5 » une fois la colonne triée (le tri textuel est fait).
- **`Searchable`** : annonce « N élément(s) sélectionné(s) non affiché(s) ».
- **Sans `FieldVariantName`**, une colonne `Button` n'affiche rien (le runtime affiche son texte).

## `DataGrid` (classique, déprécié)
- Colonnes, lignes et données : le moteur ne les connaît pas (la vue ne rend que l'en-tête et le message vide). Messages « Aucun élément à afficher » (`Items` vide) et « Cette table n'est connectée à aucunes données » à distinguer ; ligne active `rgb(239,201,8)`, survol `rgb(255,217,41)`.

## Classiques
- **`Toggle`** : `Default` s'applique même en `Disabled` (non vérifié).
- **`ComboBox`** : `SearchText` (saisie publiée, gardée après fermeture).
- **`DatePicker`** : liste des années pilotée au clavier.
- **`Slider`** : `Layout` vertical (rail vertical) ; poignée 24×24 par défaut (le catalogue dit `HandleSize` 42) ; survol de piste et de poignée.
- **`Radio`** : pas horizontal entre options (≈ 75–78).
- **`Circle` / `Arrow`** : SVG `viewBox` = W×H (`preserveAspectRatio` meet/none), bordure en ellipse séparée de trait `BorderThickness` ; `Arrow` = cercle + polygone flèche.
- **Appui** : la couleur d'appui ne persiste pas pointeur sorti hors de `Circle`/`Arrow` (pseudo-classe `:active`).

## `Attachments` / `AddMedia`
- **`Attachments`** : avec pièce, ligne de 38,5 (icône 23×23, nom en bouton 17,33 px, statut « Non enregistré » 13 px, bouton × 38,5×38,5, aria « Supprimer <nom> ») ; demande les pièces côté moteur.
- **`AddMedia`** : avec image, « Modifier l'image », l'image n'étant pas affichée ; demande l'état `Media` côté moteur.

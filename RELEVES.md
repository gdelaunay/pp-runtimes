# RELEVES — à relever par l'interface (Studio / player)

Captures, clics, boutons. App « Relevés », gd-dev, tablette 1366×768, fr-FR.

## Comportements
- **`DatePicker`** : liste des années pilotée au clavier (look et comportement).
- **`Attachments`** : ajout et suppression d'une pièce, « Non enregistré », effet du ×. Modèle de données côté moteur (propriétés exposées, lisibles via des labels).
- **`AddMedia`** : « Modifier l'image » avec image chargée. État `Media` / `FileName` côté moteur.
- **`DataGrid` classique (déprécié)** : « Aucun élément à afficher » (`Items` vide) vs « Cette table n'est connectée à aucunes données ».
- **Appui tenu, pointeur sorti** : `:active` persiste-t-il tant que le bouton est tenu, sur les contrôles à `.pp-hover` ? (un vrai appui est requis : les événements synthétiques ne déclenchent pas `:active`.)

## À confirmer
- **`ModernDataGrid`, `SelectionFill`** (jaune `rgb(255,217,41)`) : quel slot du thème ? À déduire d'un relevé en changeant le thème ; le runtime laisse celui de Fluent (`brand`).

# RAPPORT RELEVES DOM

Résultats de relevés DOM (player publié, app « Relevés », gd-dev, tablette 1366×768, fr-FR).

## `Slider`
- Poignée par défaut : **24×24**.
- Le catalogue (`controls.json`) indique `HandleSize` 42 : à corriger, le runtime rend aujourd'hui une poignée trop grosse.

## Appui maintenu, pointeur sorti (bouton)
- `PressedFill` (`rgb(61,52,19)`) **persiste** tant que le clic est tenu, même pointeur hors du bouton. Transition 0 s.
- Un bouton focus (après clic ou Tab) garde la couleur `PressedFill` jusqu'à la perte du focus.
- Source : commit `033552c`, `RELEVES-STUDIO-DOM.md`, lots 8e à 8g (Radio, ComboBox, ListBox, Icon, Image et formes aussi relevés).

## `DataGrid` classique
- Ligne survolée `rgb(255,217,41)`, texte `rgb(0,0,0)` (`HoverColor`) ; ligne sélectionnée `rgb(239,201,8)` (`SelectionFill`).
- Message « Aucun élément à afficher » : 24 px, couleur `Color`, police `Font`, centré.
- Source : `033552c`, ligne 443.

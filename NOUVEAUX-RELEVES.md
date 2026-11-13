# Nouveaux relevés

Questions ouvertes par les développements, pour une prochaine passe de relevés. Même méthode que [RELEVES-A-FAIRE.md](RELEVES-A-FAIRE.md) ; une fois relevée, une entrée part dans [RELEVES-STUDIO.md](RELEVES-STUDIO.md) ou [RELEVES-DOM.md](RELEVES-DOM.md).

## `Size` par défaut des classiques non mesurés

Mesuré : `Label`, `Classic/TextInput`, `Classic/DropDown`, `Classic/CheckBox`, `Classic/Radio`, `HtmlViewer` à 13 et `Classic/Button` à 15, contre 21 et 24 dans la doc de Microsoft (environ 1,6 fois la valeur réelle). Le catalogue garde la valeur de la doc pour les autres.

| Contrôle | Catalogue |
|---|---|
| `Classic/DatePicker` | 24 |
| `Classic/ComboBox`, `Classic/Toggle`, `ListBox`, `Lookup`, `DataTable`, `DataGrid`, `Attachments` | 21 |
| `Timer` | 13 |
| `AddMedia` | 11 |

Lire `<contrôle>.Size` au player, sans `Size` dans le YAML. Si l'écart suit le même rapport, corriger le catalogue.

## Hauteur automatique

- `Label` à `AutoHeight` vrai, `Text` vide : `Height` lue en formule (une ligne + padding, ou le padding seul ?).
- Modernes à `AutoHeight` (`ModernText`, `ModernLink`) et `HtmlViewer` : `Height` lue en formule pour un texte de 1, 2 et 4 lignes, `Size` par défaut et à 20 ; `line-height` du nœud de texte dans le DOM (hypothèse de l'utilisateur : 1,4 × `Size` pour les modernes).
- `Label` à `AutoHeight` vrai dans un conteneur auto (`AlignInContainer` `Stretch` et `Start`) : `Height` et `Y` lus en formule.

## Galeries

- `Selected` après un changement d'`Items` sans identité de ligne (`AddColumns(Sequence(gN))`, `gN` 50 → 40, ligne 2 sélectionnée) : Studio revient à la 1re ligne, le moteur garde la position (règle « sans écriture » du player). À relever au player publié.
- `TemplateHeight` d'une galerie flexible collée (320 × 400) : 340 relevé, alors que le défaut `TemplateSize` du catalogue vaut 280 pour cette variante.
- Lignes hors champ dans le DOM : galB (200 de haut, défilée à la ligne 5) rend les lignes 3 à 7 pour 5 et 6 visibles ; galA en rend 3 pour 2. Règle exacte du player.

## Conteneurs

- Enfant masqué (`Visible` faux) dans un conteneur auto ou grille : sort-il du calcul (les suivants remontent) ? Lire `X` des frères.
- `DropShadow` d'un conteneur autre que `Light` : `box-shadow` de `.appmagic-borderfill-container` pour `Semilight`, `Regular`, `Semibold`, `Bold`, `ExtraBold`.

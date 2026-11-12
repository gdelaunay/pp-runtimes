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

## Conteneurs

- Enfant masqué (`Visible` faux) dans un conteneur auto ou grille : sort-il du calcul (les suivants remontent) ? Lire `X` des frères.
- `DropShadow` d'un conteneur autre que `Light` : `box-shadow` de `.appmagic-borderfill-container` pour `Semilight`, `Regular`, `Semibold`, `Bold`, `ExtraBold`.

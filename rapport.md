# Rapport de relevés — fiche-dev.md (N1, N10)

Date : 2026-11-08. App `Essai Nouvelle App`, environnement « Développement », Screen7, table `Projets pp`.

**Limites** : lectures sur captures d'écran, sans DevTools (canvas en iframe cross-origin). Tout est mesuré au **player publié** ; la preview de Studio n'a servi qu'à un essai de N10 avec l'ancien `R9 patch` (sans valeur). `galT` = `Sort(Filter('Projets pp'; StartsWith(Nom; "rel_")); Nom)` (grande galerie du haut) ; `galC` = galerie sur `colR` (petite, à sa droite, **triée par `Nom`**) ; `lblSelT`/`lblSelC` = libellés de sélection sous les galeries.

**Banc modifié** puis publié (`OnSelect` / `Text`) :
- `R9 patch` : `Patch('Projets pp'; LookUp('Projets pp'; Nom = "rel_001"); {Budget: Rand() * 1000})`.
- `R7 last` : `Remove` de `rel_B` seul, table puis `colR`.
- `R9 base` : v1 `Remove` de `rel_B` dans la table puis `Patch` de `rel_D` ; v2 `Remove(colR; B)` puis `Patch(colR; D; {Nom: "rel_D2"})`.
- `R9 seed` : `ClearCollect(colR; ForAll(["rel_A"; "rel_AA"; "rel_B"; "rel_C"; "rel_D"; "rel_E"]; {Nom: Value}))` (v1 avec `rel_X` à la place de `rel_AA`).
- `R9 remove` : `Refresh('Projets pp')`.
- Libellé `lblR9` : v1 `CountRows(galT.AllItems) | galT.Selected.Nom | Budget de rel_001` ; v2 `CountRows(galT.AllItems) | CountRows(galS.AllItems) | galT.Selected.Nom | galS.Selected.Nom`.

| N | Statut |
|---|--------|
| N1 | Mesuré (player) |
| N10 | Mesuré (player et preview) |

## N1 — Sélection de galerie quand l'enregistrement disparaît

Protocole (player, de zéro : `Seed A-E`, B sélectionné dans `galT` et `galC`) :

| Action (sur la table, puis `colR` pour `galC`) | `galT` (table) | `galC` (collection) |
|---|---|---|
| `Remove` de B seul (`R7 last`), 2 essais → A, C, D, E | **vide** | **C** (même position) |
| `Remove` de B + renommage de C en Z (`R7 B+C`), 1 essai de plus → A, D, E, Z | **A** (première ligne) | **A** (première ligne) |
| `Remove` de B + `Patch` de D, table seule (`R9 base` v1), 1 essai → A, C, D, E | **A** (première ligne) | B (`colR` inchangée) |
| `Remove` de B + `Patch` (renommage D→D2), collection seule (`R9 base` v2), 1 essai → A, C, D2, E | — | **A** (première ligne) |
| `ClearCollect` avec `rel_AA` inséré avant B (`R9 seed`), 1 essai → A, AA, B, C, D, E | — | **rel_AA** (même position) |

- Sur la table, un `Remove` du sélectionné donne **vide** s'il est seul, **première ligne** s'il est accompagné d'une autre écriture (renommage de C ou `Patch` de D). Le renommage du suivant n'est donc pas la cause : toute autre écriture dans la même action suffit.
- Sur la collection, `Remove` seul garde la position (C) ; avec renommage de C, retombe sur A.
- `ClearCollect` : la sélection suit la **position**, pas l'identité (B décale en 3ᵉ ligne, la sélection reste en 2ᵉ). Un premier essai avec `rel_X` ne départageait rien (`galC` est triée par `Nom`, X arrive en dernier).
- Règle mesurée : `Remove` seul → table vide, collection même position ; `Remove` + autre écriture dans la même action → première ligne (table et collection) ; `ClearCollect` → même position.

## N10 — Sélection au-delà des lignes chargées après une écriture

Banc : `galT`, 300 lignes chargées (trois paquets, `lblR9` : `300`), défilée jusqu'à la dernière (`rel_300`) qui est sélectionnée.

**Après `R9 patch`** (écriture de `rel_001`, premier paquet ; lecture à 4 s et 12 s) :
- `lblR9` : `300 | | 82,04` : 300 lignes, **sélection vide**, `Budget` écrit.
- La galerie **reste en bas** (`rel_295` à `rel_300`) : pas de retour en haut.

**Après `Refresh('Projets pp')`** (`rel_300` resélectionnée ; lecture à 4 s et 12 s) :
- `lblR9` : toujours `300 | | 82,04`.
- La galerie **saute de la fin vers `rel_194`–`rel_200`** (en dessous, `rel_204`… restent défilables) : pas de retour en haut non plus.
- Cause du saut et nombre réel de lignes chargées non établis (le compteur dit 300).

**Preview de Studio** (nouveau `R9 patch`) : après `R9 patch` : 300 lignes, sélection vide, défilement resté en bas (comme au player). Après `Refresh` (`rel_300` resélectionnée) : 300, sélection vide, défilement **resté en bas** (pas de saut vers `rel_200` comme au player).

**`galS` au player** (sans `Sort`, 200 lignes chargées, défilée à `rel_152`) : après `Refresh` : retour **en haut** (`rel_001`), 200 lignes, sélection `rel_001` (première ligne). `galT` (triée) ne revient pas en haut et perd sa sélection.

Conclusion : au player, une écriture d'une autre ligne ou un `Refresh` ne remettent pas `galT` en haut et gardent `CountRows(AllItems)` à 300, mais **la sélection est perdue** (vide). Le `Refresh` déplace en plus le défilement vers la ligne ~200. Cela diffère du N2 sur `galS` (sans `Sort`, retour en haut à 200 lignes) : la galerie triée de `galT` ne se comporte pas comme celle de `galS`.

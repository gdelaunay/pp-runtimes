# Fiche de relevés — N1 et N10, restes après R1–R9 et N2–N9

Les relevés R1–R9 et N2–N9 sont intégrés (comportements dans `canvas/docs/support.md`, avancement dans `canvas/ROADMAP.md`, détail dans la doc des modules ; `rapport.md` supprimé). Le dernier cycle a été mesuré en preview de Studio **et** au player publié : c'est le player qui départage — N2 notamment, où il recharge la galerie après une écriture ou un `Refresh` alors que la preview garde le chargement (le runtime suit le player). Cette fiche porte ce qui reste à mesurer. Une entrée par relevé : question, état actuel du code, ce qui change selon le résultat. La fiche est supprimée quand tout est intégré ; les points déjà suivis ailleurs (garde-fou live `--env`, étapes 4.3 et 4.4 du ROADMAP) ne sont pas redits ici.

Méthode : voir l'historique de `fiche-dev.md` (cadre, environnements de test, gabarit de rapport). En résumé : app canvas de test sur gd-dev, player publié et preview de Studio, DevTools ou captures à 60 i/s, on note ce qui est observé sans l'interpréter. Le canvas est dans une iframe cross-origin : pas de lecture par script depuis la page, DevTools à ouvrir sur le contexte de l'iframe.

## À mesurer

### N1 — Sélection de galerie quand l'enregistrement disparaît (conflit de deux relevés)

- **Relevé (player)** : table (`galT`) : `Remove` du sélectionné B **seul** → sélection **vide** (2 essais) ; avec **une autre écriture dans la même action** (renommage de C en Z, ou `Patch` de D) → **première** ligne (le renommage n'est pas la cause). Collection (`galC`) : `Remove` seul → C (même position, 2 essais) ; avec renommage de C ou `Patch` de D → première ligne ; `ClearCollect` avec une ligne insérée avant B (`rel_AA`) → la sélection suit la **position** (`rel_AA`). Détail dans `rapport.md`.
- **État actuel** : `SelectedRowAsync` (`Runtime.Galleries.cs`) suit la position ; dernière ligne supprimée : collection → nouvelle dernière, table → plus de sélection. Divergence consignée dans `support.md#galeries`. Le runtime ne reproduit ni la sélection vide d'une table après un `Remove` au milieu, ni la première ligne quand une autre écriture accompagne le `Remove`.
- **À intégrer** : règle mesurée complète — `Remove` seul : table → vide, collection → même position ; `Remove` accompagné d'une autre écriture dans la même action (table ou collection) → première ligne ; `ClearCollect` → même position.

### N10 — Sélection au-delà des lignes chargées après un rechargement (né de N2)

- **Question** : une galerie sur une table de plus de 100 lignes, défilée jusqu'à la ligne 150 qui est sélectionnée ; après un `Patch` d'une ligne du premier paquet (ou un `Refresh`), la galerie se recharge (100 lignes, défilement en haut). Que vaut alors `Galerie.Selected` : blank, la première ligne, ou la ligne 150 rechargée ? Et le défilement revient-il bien en haut ?
- **Relevé (player, `galT`, 300 lignes, dernière sélectionnée)** : après un `Patch` de `rel_001` : `Selected` **vide**, `CountRows(AllItems)` **300**, défilement **resté en bas** (pas de retour en haut). Après `Refresh('Projets pp')` : compteur **300**, sélection vide, défilement qui **saute vers `rel_194`–`rel_200`** (pas en haut). Preview de Studio : mêmes résultats pour le `Patch` (300, sélection vide, défilement en bas) ; après `Refresh`, 300, sélection vide, défilement en bas (pas de saut vers 200). `galS` (sans `Sort`, défilée à `rel_152`, 200 chargées) après `Refresh` : retour en haut, 200 lignes, sélection sur `rel_001`.
- **État actuel** : le runtime perd la sélection (règle de la dernière ligne d'une table supprimée, déjà relevée pour `Remove`, étendue de fait au rechargement) ; le front ne remet pas le défilement en haut (galeries non rendues, étape 4.4). Divergence notée dans `support.md#galeries`.
- **À intégrer** : une galerie triée (`Sort`) garde ses lignes et son défilement après une écriture ou un `Refresh` (au player, `Refresh` la fait sauter vers `rel_200`), mais perd sa sélection ; une galerie non triée revient en haut avec la première ligne sélectionnée.

## Après chaque relevé intégré

Le comportement va dans `canvas/docs/support.md`, l'avancement dans `canvas/ROADMAP.md`, le détail dans la doc du module (`canvas/docs/frontend/`, `canvas/docs/engine/`) ; l'entrée disparaît de la fiche ; les mentions « non relevé », « par choix », « divergence » correspondantes sortent des docs.

## État du banc (dernier cycle)

- App `Essai Nouvelle App` (gd-dev), **publiée** (Réactif, réglages d'affichage d'origine) :
  - Screen1 : libellés `App W×H | Ec W×H | S | orientation` (tailles d'écran).
  - Screen4 : contrôles modernes `Button1`, `TextInput2`, `Combobox1`, `Checkbox1`, `Toggle1` sur `DisplayMode = gMode`, boutons `bEdit`, `bView`, `bDis`.
  - Screen7 : `galC` (collection `colR`), `galT` (`Sort(Filter('Projets pp'; StartsWith(Nom; "rel_")); Nom)`), `galS` (recherche sur la table, `txtS`), libellés `lblSelC`/`lblSelT`/`lblCnt`, boutons `Seed A-E` (efface aussi les `rel_` de la table), `Seed 300`, `R7 B+C` (`Remove` B + renommage C en Z), `R7 last` (`Remove` de `rel_B` seul), `Clean`, `R9 seed` (`ClearCollect` de `colR` avec `rel_AA`), `R9 patch` (écrit `Budget` de `rel_001`), `R9 base` (`Remove` de `rel_B` + renommage de `rel_D` en `rel_D2`, dans `colR`), `R9 remove` (`Refresh('Projets pp')`) ; `lblR9` affiche `CountRows(galT.AllItems) | CountRows(galS.AllItems) | galT.Selected.Nom | galS.Selected.Nom`. Le bouton `Refresh` temporaire (N2) a été supprimé.
  - Classiques pilotés par les modes : `lbl3`, `btn3`, `txt3`.
- `Projets pp` contient **300 lignes** (`rel_001`…`rel_300`, reseedées par `Seed 300` ; `rel_R1 patch` n'existe plus, `R9 base` pointe sur `rel_R1`, à recréer par `R1`) ; `Clean` les supprime.
- `Projet pp` (schéma, préfixe `pptst_`) : `Nom`, `Budget` (Devise), `Statut` (Option, défaut Aucun), `Actif` (Oui/Non, défaut Oui), `Date de début`, propriétaire système, colonnes calculées (`pptst_fx*`). Écriture d'un choix : `'Statut (Projets pp)'.Actif` accepté dans `Patch`, `LookUp(Choices(…); Value = …)` refusé.

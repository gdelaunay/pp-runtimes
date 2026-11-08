# Fiche de relevés — N1 et N10, restes après R1–R9 et N2–N9

Les relevés R1–R9 et N2–N9 sont intégrés (comportements dans `canvas/docs/support.md`, avancement dans `canvas/ROADMAP.md`, détail dans la doc des modules ; `rapport.md` supprimé). Le dernier cycle a été mesuré en preview de Studio **et** au player publié : c'est le player qui départage — N2 notamment, où il recharge la galerie après une écriture ou un `Refresh` alors que la preview garde le chargement (le runtime suit le player). Cette fiche porte ce qui reste à mesurer. Une entrée par relevé : question, état actuel du code, ce qui change selon le résultat. La fiche est supprimée quand tout est intégré ; les points déjà suivis ailleurs (garde-fou live `--env`, étapes 4.3 et 4.4 du ROADMAP) ne sont pas redits ici.

Méthode : voir l'historique de `fiche-dev.md` (cadre, environnements de test, gabarit de rapport). En résumé : app canvas de test sur gd-dev, player publié et preview de Studio, DevTools ou captures à 60 i/s, on note ce qui est observé sans l'interpréter. Le canvas est dans une iframe cross-origin : pas de lecture par script depuis la page, DevTools à ouvrir sur le contexte de l'iframe.

## À mesurer

### N1 — Sélection de galerie quand l'enregistrement disparaît (conflit de deux relevés)

- **Question** : B sélectionné, `Remove(B)` et renommage de C en Z dans la même action : la sélection retombe sur la **première** ligne — reproduit en preview (2 essais) et au player publié (3 essais), identique sur table et sur collection (le relevé initial n'était pas un bruit). Ce qui distingue ce cas du `Remove` simple et du `ClearCollect` (les deux vérifiés « même position ») reste à trouver.
- **État actuel** : `SelectedRowAsync` (`Runtime.Galleries.cs`) suit la position ; dernière ligne supprimée : collection → nouvelle dernière, table → plus de sélection. Divergence consignée dans `support.md#galeries`.
- **À faire** : au player publié, rejouer trois cas dos à dos sur le même banc : `Remove` du sélectionné seul (attendu : position), le même avec renommage du suivant dans la même action (observé : première), et `ClearCollect` avec nouvelle ligne au milieu (attendu : position). Si « première » ne tient qu'avec le renommage, la règle candidate est « la sélection saute quand le record qui suivait le disparu est lui-même ôté ou déplacé dans la même action » — la tester avant de la coder. Piste à écarter en même temps : le tri de la galerie (`galS`, sans tri, affichait A, Z, D, E quand `galT` affichait A, D, E, Z).

### N10 — Sélection au-delà des lignes chargées après un rechargement (né de N2)

- **Question** : une galerie sur une table de plus de 100 lignes, défilée jusqu'à la ligne 150 qui est sélectionnée ; après un `Patch` d'une ligne du premier paquet (ou un `Refresh`), la galerie se recharge (100 lignes, défilement en haut). Que vaut alors `Galerie.Selected` : blank, la première ligne, ou la ligne 150 rechargée ? Et le défilement revient-il bien en haut ?
- **État actuel** : le runtime perd la sélection (règle de la dernière ligne d'une table supprimée, déjà relevée pour `Remove`, étendue de fait au rechargement) ; le front ne remet pas le défilement en haut (galeries non rendues, étape 4.4, et le protocole ne porte pas d'ordre de remise en haut). Divergence possible non relevée, notée dans `support.md#galeries`.
- **À faire** : banc `Projets pp` (301 lignes), galerie sur la table, défilement en bas, `Select` de la dernière ligne, puis `Patch` d'une ligne du premier paquet ; lire `Galerie.Selected.Nom`, `CountRows(Galerie.AllItems)` et la première ligne visible. Selon le résultat : garder la sélection au-delà de la fenêtre (la résoudre sur `Items` complet) ou confirmer la perte.

## Après chaque relevé intégré

Le comportement va dans `canvas/docs/support.md`, l'avancement dans `canvas/ROADMAP.md`, le détail dans la doc du module (`canvas/docs/frontend/`, `canvas/docs/engine/`) ; l'entrée disparaît de la fiche ; les mentions « non relevé », « par choix », « divergence » correspondantes sortent des docs.

## État du banc (dernier cycle)

- App `Essai Nouvelle App` (gd-dev), **publiée** (Réactif, réglages d'affichage d'origine) :
  - Screen1 : libellés `App W×H | Ec W×H | S | orientation` (tailles d'écran).
  - Screen4 : contrôles modernes `Button1`, `TextInput2`, `Combobox1`, `Checkbox1`, `Toggle1` sur `DisplayMode = gMode`, boutons `bEdit`, `bView`, `bDis`.
  - Screen7 : `galC` (collection `colR`), `galT` (table `Projets pp`), `galS` (recherche sur la table, `txtS`), libellés `lblSelC`/`lblSelT`/`lblCnt`, boutons `Seed A-E`, `Seed 300`, `R7 B+C`, `Clean`, `R9 seed`, `R9 patch`, `R9 base`, `R9 remove`. Le bouton `Refresh` temporaire (N2) a été supprimé.
  - Classiques pilotés par les modes : `lbl3`, `btn3`, `txt3`.
- `Projets pp` contient **301 lignes** (`rel_001`…`rel_300`, `rel_R1 patch`) ; `Clean` les supprime.
- `Projet pp` (schéma, préfixe `pptst_`) : `Nom`, `Budget` (Devise), `Statut` (Option, défaut Aucun), `Actif` (Oui/Non, défaut Oui), `Date de début`, propriétaire système, colonnes calculées (`pptst_fx*`). Écriture d'un choix : `'Statut (Projets pp)'.Actif` accepté dans `Patch`, `LookUp(Choices(…); Value = …)` refusé.

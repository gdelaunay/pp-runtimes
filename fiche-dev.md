# Fiche de relevés — restes après R1–R9

Les relevés R1–R9 sont intégrés (comportements dans `canvas/docs/support.md`, écarts traités dans le code). Cette fiche porte ce qui reste à mesurer ou à revérifier contre Power Apps. Une entrée par relevé : question, état actuel du code, ce qui change selon le résultat. La fiche est supprimée quand tout est intégré ; les points déjà suivés ailleurs (garde-fou live `--env`, étape 4.3 du ROADMAP) ne sont pas redits ici.

Méthode : voir l'historique de `fiche-dev.md` (cadre, environnements de test, gabarit de rapport). En résumé : app canvas de test sur gd-dev / SharePoint GOULWEN-DEV, player de bureau et preview de Studio, DevTools ou captures à 60 i/s, on note ce qui est observé sans l'interpréter.

## À mesurer

### N1 — Sélection de galerie quand l'enregistrement disparaît (conflit de deux relevés)

- **Question** : B sélectionné, `Remove(B)` et renommage de C en Z dans la même action : la sélection retombe-t-elle sur la ligne à la même position (D) ou sur la première (A) ? Un premier relevé donnait A ; un cas vérifié dans Studio avant (ClearCollect : la ligne à la même position) donne la position. Un seul des deux scénarios est démontrable en test, la règle « position » a garde la main.
- **État actuel** : `SelectedRowAsync` (`Runtime.Galleries.cs`) suit la position ; dernière ligne supprimée : collection → nouvelle dernière, table → plus de sélection (relevé R7, non contredit).
- **À faire** : reproduire le cas sur collection ET sur table (mêmes données, A à E), player et Studio, plusieurs essais. Si « première » se confirme pour ce cas, trouver ce qui le distingue du ClearCollect vérifié ; sinon lever la divergence dans `support.md#galeries`.

### N2 — Pagination après une relecture de la table

- **Question** : le chargement repart-il à 100 seulement quand `Items` change de valeur (recherche, tri), ou aussi après `Refresh` / une écriture sur la même table ?
- **État actuel** : seule une valeur neuve de `Items` sans écriture dans une table de l'app depuis la lecture précédente (nouvelle requête) remet le compteur à 100 ; après une écriture ou un `Refresh`, le chargement est gardé (`_items`/`_writes`, `Runtime.Controls.cs`). La recherche est relevée, la relecture ne l'est pas.
- **À faire** : galerie sur la table de 300 lignes, descendre pour charger 200–300, faire `Refresh` via un bouton sans toucher au texte, relire `CountRows(Gallery1.AllItems)`. Pareil après une écriture (`Patch` d'une ligne).

### N3 — Pagination sur une liste SharePoint

- **Question** : une galerie sur une liste SharePoint de plus de 250 éléments charge-t-elle 100 par 100 comme Dataverse, et repart-elle à 100 quand `Items` change ?
- **État actuel** : le runtime pagine toutes les tables de l'app pareil (`Paged`, `Runtime.Controls.cs`).
- **À faire** : compléter `test_transformation_Voitures` au-delà de 250, rejouer le protocole R8 (compteur au chargement, puis à chaque fin de défilement, puis recherche/effacement).

### N4 — Zone de notifications (`ShowStatusBar`) sur l'appareil mobile

- **Question** : sur mobile (ou le player mobile), le réglage affiche-t-il une bande, de quelle hauteur, et `App.Height` la déduit-il ?
- **État actuel** : rien n'est rendu ; le player de bureau n'a aucun effet (relevé R1). Le réglage vise l'appareil mobile, non mesuré.
- **À faire** : preview de Studio en vue téléphone, ou le player mobile ; hauteur de bande, `App.Height`, position d'un contrôle en `Y = 0`, en Fixe et en Réactif.

### N5 — Suivi de `App.Width` pendant un redimensionnement (Réactif)

- **Question** : `App.Width` suit-il la fenêtre en temps réel ou à la fin du geste, avec quel délai ?
- **État actuel** : envoi de `resize` après 150 ms sans changement (`frame.tsx`) — choix d'hôte, rien ne le justifie ni ne l'invalide.
- **À faire** : enregistrer l'écran pendant un redimensionnement lent dans le player d'une app Réactive avec un libellé `=App.Width`. Si le suivi est continu, le délai tombe (ou descend beaucoup).

### N6 — Échelle Figée au redimensionnement (confirmé une fois, à confirmer)

- **Question** : en Fixe, le player recalcule-t-il vraiment l'échelle au redimensionnement de la fenêtre, ou reste-t-il celle du chargement (avec barres de défilement) ?
- **État actuel** : relevé deux fois sans rechargement → pas de recalcul (documenté dans `support.md#rendu`) ; notre sous-fenêtre de dev recalcule, elle.
- **À faire** : un redimensionnement large (ex. 492 → 1376) sur l'app publiée, sans recharger, position des rectangles de coin relue sur capture.

### N7 — Curseur des modes `View` et `Disabled`

- **Question** : quel curseur sur un contrôle en `View`, sur un contrôle en `Disabled` (le survol de ces modes ne change rien par ailleurs — relevé R3) ?
- **État actuel** : `not-allowed` en `Disabled` par choix, rien en `View` (`chromeStyle`, `style.ts`).
- **À faire** : survol du Label/Bouton/TextInput piloté par les trois modes, capture du curseur ou `cursor` calculé dans DevTools si le DOM est atteignable.

### N8 — Tailles d'écran : ce que le relevé n'a pas pu lire

- **Questions** : formules par défaut affichées par le volet des propriétés pour `Screen.Size` et `Screen.Orientation` (le relevé n'a pas pu les lire) ; `Size` aux valeurs 2 et 3 et sous `MinScreenWidth` ; `Width`/`Height` d'un écran écrits dans le code source du `.pa.yaml` ou seulement dans le volet ; les défauts des autres `DocumentAppType` (web, et les deux vus étaient-ils téléphone et tablette ?).
- **État actuel** : les formules sont celles de la doc Microsoft rejouées (`reference/app-screen.json`) ; les défauts téléphone/tablette viennent de la doc, un seul type confirmé au relevé (`[1200; 1800; 2400]`, minima 640).
- **À faire** : une app de chaque type (téléphone, tablette, web), lire les formules du volet de propriétés de l'écran et le code source ; faire défiler la largeur de fenêtre entre 300 et 2500 par pas de 50 px et recopier `Screen1.Size` à chaque seuil (les deux comparaisons de bord incluses).

### N9 — Ligne recréée par `Patch` : colonnes non testées

- **Questions** : une colonne choisie (`Statut`) et une monétaire (`Montant`) absentes d'une ligne recréée : vides ou valeur par défaut de la colonne ? Le propriétaire (`Owner`) est-il repris, vide, ou mis à l'utilisateur qui écrit ?
- **État actuel** : la recréation n'écrit que les changements et la clé (`Merged`, `Runtime.Data.cs`) ; le relevé n'a porté que sur `Nom` (texte) et une date vide.
- **À faire** : sur la table de relevés avec `Nom`, `Montant`, `Statut` (choix) et propriétaire, rejouer R9 (Set → Remove → Patch) et lire la ligne entière dans Dataverse. Profiter du passage pour vérifier l'upsert en direct (`PATCH` sans `If-Match`), suivi au ROADMAP (« Écritures à vérifier en direct »).

## Après chaque relevé intégré

Le comportement va dans `canvas/docs/support.md`, l'avancement dans `canvas/ROADMAP.md`, le détail dans la doc du module (`canvas/docs/frontend/`, `canvas/docs/engine/`) ; l'entrée disparaît de la fiche ; les mentions « non relevé », « par choix », « divergence » correspondantes sortent des docs.

# Rapport de relevés — fiche-dev.md (restes après R1–R9)

Date : 2026-11-08. App `Essai Nouvelle App`, environnement « Développement », Power Apps Studio (make.powerapps.com), table `Projets pp` (Dataverse).

**Limite générale** : tout a été mesuré dans la **preview de Studio** (bouton Lecture), pas dans le player publié (aucune publication faite). Lectures faites sur captures d'écran, sans DevTools : le DOM de la preview est dans des iframes cross-origin (`authoring.*.island.powerapps.com`), inaccessible par script.

| N | Statut |
|---|--------|
| N1 | Mesuré (preview) |
| N2 | Mesuré (preview) |
| N3 | Non fait |
| N4 | Non fait |
| N5 | Non fait |
| N6 | Non fait |
| N7 | Non mesurable |
| N8 | Partiel |
| N9 | Non fait |

## N1 — Sélection de galerie quand l'enregistrement disparaît

Banc : Screen7, `galC` (collection `colR`), `galT` (table `Projets pp`), étiquettes `lblSelC` / `lblSelT`. Le rattachement collection/table est déduit des noms de contrôles et de la formule du bouton `R7 B+C`, non revérifié dans les `Items`.

Protocole (2 essais, de zéro : `Clean`, `Seed A-E`) : B sélectionné dans les deux galeries, puis `R7 B+C` = `Remove` de `rel_B` et renommage de `rel_C` en `rel_Z`, sur la table puis sur `colR`.

- Essai 1 et essai 2, identiques : après l'action, `galC` et `galT` affichent A, D, E, Z ; **les deux sélections retombent sur A** (première ligne), pas sur D (même position).
- Table et collection donnent le même résultat.
- À noter, non interprété : `galS` (recherche sur la table, sans tri) affiche A, Z, D, E au même moment.

Conclusion : le relevé initial (A) est reproduit. Le cas ClearCollect « même position » reste à rapprocher de celui-ci. Non fait : player publié.

## N2 — Pagination après relecture

Banc : Screen7, `galS` = `Filter('Projets pp'; StartsWith(Nom; txtS.Text))`, `lblCnt` = `CountRows(galS.AllItems)`. Table semée à 300 lignes (`Seed 300`). Un bouton `Refresh('Projets pp')` a été ajouté temporairement, puis supprimé.

- Au chargement : n = 100. En descendant en fin de liste : 200, puis 300.
- `Refresh` (texte intact) : n **reste 300**. Un passage à 200 est lu juste après le clic, puis retour à 300 (observé 2 fois). Position de défilement inchangée (autour de `rel_217`).
- Écriture sur la même table (`R9 seed` = `Patch` d'une nouvelle ligne, puis `R9 patch`) : n reste 300 (passage transitoire à 200 lu une fois après `R9 seed`, aucun après `R9 patch`).

Conclusion : ni `Refresh` ni une écriture ne remettent le compteur à 100, en preview. Cohérent avec le code (`_items`/`_writes`). Le passage transitoire à 200 n'est pas expliqué (rechargement par pages de 100 ?).

## N3 — Pagination sur une liste SharePoint

Non fait : `test_transformation_Voitures` est sur un autre environnement (GOULWEN-DEV) et exige de dépasser 250 éléments, ce qui modifie la liste. À faire séparément.

## N4 — `ShowStatusBar` sur mobile

Non fait : demande un appareil ou le player mobile, la preview de Studio n'a pas été utilisée dans ce but.

## N5, N6 — Redimensionnement de la fenêtre (Réactif / Fixe)

Non faits : il faut le player de l'app publiée. Publier modifie l'app, donc à valider avec toi.

## N7 — Curseur des modes `View` et `Disabled`

Non mesurable : les captures n'incluent pas le vrai curseur de la souris et le DOM de la preview est inaccessible (iframes cross-origin). Demande un relevé manuel ou DevTools ouvert à la main dans le player.

## N8 — Tailles d'écran

Partiel (app téléphone 640 × 1136) : les propriétés `Size` et `Orientation` **n'apparaissent pas** dans la liste déroulante des propriétés de l'écran (liste : `BackgroundImage` … `OnVisible`, `Width`), donc leurs formules par défaut ne sont pas lisibles dans le volet. Même constat que le relevé précédent. Les apps tablette et web, le code source `.pa.yaml` et le balayage de largeur n'ont pas été faits.

## N9 — Ligne recréée par `Patch`

Non fait : colonnes `Statut` (choix), `Montant`, propriétaire à vérifier dans `Projets pp`, et lecture de la ligne dans Dataverse.

## État laissé

- `Projets pp` contient **301 lignes** (`rel_001`…`rel_300` et `rel_R1 patch`). `Clean` les supprime.
- Studio : un bouton a été inséré puis supprimé sur Screen7, rien n'a été enregistré ni publié à ma connaissance ; une sauvegarde automatique de brouillon reste possible.

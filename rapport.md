# Rapport de relevés — fiche-dev.md (restes après R1–R9)

Date : 2026-11-08. App `Essai Nouvelle App`, environnement « Développement », Power Apps Studio (make.powerapps.com), table `Projets pp` (Dataverse).

**Limites** : N1 et N2 mesurés dans la **preview de Studio** puis dans le **player publié** ; N4 à N9 dans le **player publié** (N8 tablette en preview) (app publiée, fenêtre redimensionnée par script). Lectures sur captures d'écran, sans DevTools : le canvas (preview comme player) est dans une iframe cross-origin (`authoring.*.island.powerapps.com`, `runtime-app.powerplatform.com`), inaccessible par script. Les valeurs de `App.Width` valent environ 2 × la largeur de fenêtre (facteur d'affichage du poste).

| N | Statut |
|---|--------|
| N1 | Mesuré (preview et player) |
| N2 | Mesuré (preview et player, résultats différents) |
| N3 | Abandonné |
| N4 | Mesuré (player web, mode appareil, Réactif) |
| N5 | Mesuré (player, Réactif) |
| N6 | Mesuré (player, Fixe) |
| N7 | Mesuré, classiques et modernes (player, console DevTools) |
| N8 | Mesuré (téléphone dans le player, tablette en preview) ; web non créable, sous-minimum non testé |
| N9 | Mesuré (preview pour l'effet, player pour le réseau) |

## N1 — Sélection de galerie quand l'enregistrement disparaît

Banc : Screen7, `galC` (collection `colR`), `galT` (table `Projets pp`), étiquettes `lblSelC` / `lblSelT`. Le rattachement collection/table est déduit des noms de contrôles et de la formule du bouton `R7 B+C`, non revérifié dans les `Items`.

Protocole (2 essais, de zéro : `Clean`, `Seed A-E`) : B sélectionné dans les deux galeries, puis `R7 B+C` = `Remove` de `rel_B` et renommage de `rel_C` en `rel_Z`, sur la table puis sur `colR`.

- Essai 1 et essai 2, identiques : après l'action, `galC` et `galT` affichent A, D, E, Z ; **les deux sélections retombent sur A** (première ligne), pas sur D (même position).
- Table et collection donnent le même résultat.
- À noter, non interprété : `galS` (recherche sur la table, sans tri) affiche A, Z, D, E au même moment.

Player publié (3 essais de zéro : `Clean`, `Seed A-E`, B sélectionné dans `galC` et `galT`, `R7 B+C`) : identique à la preview, après l'action `galC` et `galT` affichent A, D, E, Z et **les deux sélections retombent sur A**. Aucune différence entre table et collection.

Conclusion : le relevé initial (A) est reproduit en preview (2 essais) et dans le player (3 essais). Le cas ClearCollect « même position » reste à rapprocher de celui-ci.

## N2 — Pagination après relecture

Banc : Screen7, `galS` = `Filter('Projets pp'; StartsWith(Nom; txtS.Text))`, `lblCnt` = `CountRows(galS.AllItems)`. Table semée à 300 lignes (`Seed 300`). Un bouton `Refresh('Projets pp')` a été ajouté temporairement, puis supprimé.

- Au chargement : n = 100. En descendant en fin de liste : 200, puis 300.
- `Refresh` (texte intact) : n **reste 300**. Un passage à 200 est lu juste après le clic, puis retour à 300 (observé 2 fois). Position de défilement inchangée (autour de `rel_217`).
- Écriture sur la même table (`R9 seed` = `Patch` d'une nouvelle ligne, puis `R9 patch`) : n reste 300 (passage transitoire à 200 lu une fois après `R9 seed`, aucun après `R9 patch`).

Conclusion en preview : ni `Refresh` ni une écriture ne remettent le compteur à 100 ; le passage transitoire à 200 n'est pas expliqué.

**Player publié** (même banc, table de 300 lignes, `Seed 300`, bouton `Refresh('Projets pp')` modernisé sur Screen7 ; compteur lu au zoom, défilement par la barre de la galerie) — **résultat différent de la preview** :

- Au chargement : n = 100. En descendant : 200, puis 300.
- Après une écriture (`R9 patch`, répété 3 fois, ou `R9 seed`) : n **300 → 200**, stable après 11 s, et la galerie est **remise en haut** (`rel_001`). Les relectures réseau ne demandent que 100 lignes (voir N9).
- Après `Refresh('Projets pp')` (texte de recherche intact) : même effet, n **300 → 200**, galerie remise en haut, stable après 11 s.
- Le compteur ne retombe jamais à 100 ; il ne reste pas à 300 non plus.

Conclusion : dans le player, une écriture sur la table ou un `Refresh` font **recharger la galerie** : défilement remis en haut et nombre de lignes chargées ramené à 200 (et non conservé, comme en preview). L'hypothèse « après une écriture ou un `Refresh`, le chargement est gardé » n'est confirmée que par la preview Studio, pas par le player. Cause du 200 (page de 100 + une page préchargée ?) non établie.

## N3 — Pagination sur une liste SharePoint

Abandonné (décision de l'utilisateur) : `test_transformation_Voitures` est sur un autre environnement (GOULWEN-DEV) et exige de dépasser 250 éléments.

## N4 — `ShowStatusBar` sur mobile

Player publié, Réactif, mode appareil des DevTools (téléphone, fenêtre de 393 px de large, URL avec `skipMobileRedirect=1` : le player propose sinon l'application mobile native). Libellé `App W×H | Ec W×H | S | orientation` de Screen1.

| Réglage « Afficher la zone de notifications » | App | Ec |
|---|---|---|
| Activé (état initial) | 786 × 1608 | 786 × 1608 |
| Désactivé (republié 15:17) | 786 × 1608 | 786 × 1608 |

- 1608 = 2 × (852 − 48 d'en-tête du player) : `App.Height` est la fenêtre moins l'en-tête, dans les deux cas.
- Aucune bande n'apparaît dans le player mobile du navigateur, réglage activé ou non ; `App.Height` ne change pas.

Conclusion : dans le player web en mode appareil, le réglage n'a aucun effet (cohérent avec le relevé R1 du player de bureau). Son effet éventuel est propre à l'application mobile native, non mesurable ici. Non relevé en Fixe, ni la position d'un contrôle en `Y = 0`.

## N5 — Suivi de `App.Width` pendant un redimensionnement (Réactif)

Player publié, app en Réactif, libellé `App W×H | Ec W×H S<Size> <orientation> mw640` sur Screen1. Redimensionnements par script (instantanés, pas de geste lent).

- `App.Width` suit : 2665 → 2336 à la première lecture après le redimensionnement, puis 2351 environ 2 s après (1000 : 1936 → 1951). Même écart de 15 sur la hauteur (1140 → 1155) : une barre de défilement apparaît puis disparaît.
- Fenêtre élargie (1400) : valeur finale dès la première lecture (délai < ~0,5 s).

- Geste lent à la main (observation de l'utilisateur, player, libellé `=App.Width`) : la valeur se met à jour **pendant** le redimensionnement, presque à chaque pixel, pas à la fin du geste.

Conclusion : le suivi est continu, sans attente de fin de geste. Le délai de 150 ms sans changement avant l'envoi de `resize` (`frame.tsx`) n'est pas celui du player : il doit tomber, ou descendre beaucoup (envoi à chaque changement, limité à une image d'animation). Mesure faite à l'œil, sans enregistrement ni délai chiffré.

## N6 — Échelle Figée au redimensionnement

Player publié, app passée temporairement en Fixe (portrait, rapport verrouillé, 640 × 1136).

- Premier essai invalide : à hauteur constante, l'échelle est bornée par la hauteur avant et après.
- Essai retenu : chargement dans une fenêtre étroite et haute (écran de 438 px de large dans la capture), puis élargissement jusqu'à 976 px de large **sans recharger** : l'écran garde 438 px, aucun recalcul d'échelle.

Conclusion : pas de recalcul au redimensionnement (3ᵉ confirmation, cohérent avec `support.md#rendu`). Position des rectangles de coin : ils restent aux coins de l'écran mis à l'échelle (haut gauche, bas droite), pas à ceux de la fenêtre.

## N7 — Curseur des modes `View` et `Disabled`

Relevé par l'utilisateur dans la console des DevTools (contexte iframe `runtime-app.powerplatform.com`, player de bureau) : `getComputedStyle(...).cursor` de chaque `[data-control-name]` et de ses descendants, après un clic sur `bEdit`, `bView` puis `bDis` (ordre supposé, contrôles `lbl3`, `btn3`, `txt3`). Deuxième passe : cursor calculé de chaque élément descendant.

| Mode | `lbl3` (Label) | `btn3` (Bouton) | `txt3` (TextInput) |
|---|---|---|---|
| Edit | tous `default` (2 `auto`) | `button` **pointer**, 2 `div` enfants pointer | `input` **text** ; `button`, `svg`, `polygon` internes pointer |
| View | idem | `button[disabled]` **pointer**, enfants `default` | `input` **default** (non `disabled`) ; `button`, `svg`, `polygon` pointer |
| Disabled | idem | `button[disabled]` **pointer**, enfants `default` | `input[disabled]` **default** ; `button`, `svg`, `polygon` pointer |

- **Contrôles classiques uniquement** (`lbl3`, `btn3`, `txt3`) : aucun `not-allowed` dans ces sorties. Le choix actuel du code (`not-allowed` en Disabled) n'est donc pas confirmé pour les classiques.
- **Contrôles modernes** : voir la section suivante, `not-allowed` existe pour eux en Disabled.
- Bouton : en View comme en Disabled, le `<button>` natif est `disabled` mais garde `pointer` ; seuls ses enfants perdent `pointer`.
- TextInput : le curseur `text` n'existe qu'en Edit ; en View et Disabled l'`input` est à `default` (`disabled` seulement en Disabled). Le bouton interne (`button`/`svg`, sans doute l'effacement ou la liste) garde `pointer` dans les trois modes.
- Label : aucun changement entre les modes.
- View et Disabled ne diffèrent que par l'attribut `disabled` de l'`input` ; au curseur, ils sont identiques.

### Contrôles modernes

Même protocole sur Screen4 (contrôles modernes `Button1`, `TextInput2`, `Combobox1`, `Checkbox1`, `Toggle1`, tous avec `DisplayMode = gMode` ; boutons `bEdit`, `bView`, `bDis` posant `gMode`). Ordre Edit, View, Disabled supposé.

| Mode | `Button1` | `TextInput2` | `Combobox1` | `Checkbox1` | `Toggle1` |
|---|---|---|---|---|---|
| Edit | `button`, `span` : pointer | `input` : text | `input` : text ; `span`, `svg`, `path` : pointer | `input`, `label`, `span`, `div` : pointer | `input`, `label` : pointer ; `svg`, `path` : default |
| View | `button[aria-disabled]` : **pointer** | `input` : text ; `span` : default | `input` : text ; `span` : default, chevron (`svg`, `path`) absent | idem Edit | idem Edit |
| Disabled | `button[disabled]` et `span` : **not-allowed** | `input[disabled]`, `span` : **not-allowed** | `input[disabled]`, `span[aria-disabled]`, `svg`, `path` : **not-allowed** | tout **default** (`input[disabled]`) | tout **default** (`input[disabled]`) |

- Disabled : `not-allowed` sur le bouton, le champ texte et la liste déroulante ; case à cocher et bascule perdent `pointer` (`default`), sans `not-allowed`.
- View : mêmes curseurs qu'Edit, y compris le bouton (`pointer` malgré `aria-disabled`) et le champ texte (`text`) ; seul le chevron de la liste disparaît.
- Le script marque `[aria-disabled]` dès que l'attribut existe, même à `"false"` : le marquage sur `TextInput2` en Edit n'est pas significatif.
- Écart avec les contrôles classiques : Disabled n'a `not-allowed` que sur les modernes (bouton, champ texte, liste) ; les classiques gardent `pointer` (bouton) ou `default` (champ).

## N8 — Tailles d'écran

App téléphone (Studio 640 × 1136), Réactif, player publié, largeurs obtenues en redimensionnant la fenêtre (valeurs d'`App.Width`, minimum atteignable 1087 : fenêtre minimale de Chrome). `Ec` = `App` partout.

| App.Width | Size | Orientation (hauteur 1155) |
|---|---|---|
| 1087 | 2 | vertical |
| 1151 | 2 | vertical |
| 1155 | 2 | horizontal (carré) |
| 1157 | 2 | horizontal |
| 1199 / 1201 | 2 / 2 | horizontal |
| 1783 – 1799 | 2 | horizontal |
| 1803 – 1811 | 3 | horizontal |
| 2336 – 2399 | 3 | horizontal |
| 2403 – 2751 | 4 | horizontal |

- Seuils vérifiés entre 1799 et 1803 (Size 2 → 3) et entre 2399 et 2403 (3 → 4). L'égalité exacte au seuil n'est pas atteignable : les largeurs obtenues sont impaires (1799, 1803, 2399, 2403).
- Orientation : carré (1155 × 1155) → horizontal, cohérent avec `If(Width < Height; Vertical; Horizontal)`.
- `App.SizeBreakpoints` de cette app (relu dans Studio) : **`[983; 1800; 2400]`**, `MinScreenHeight = 640`. Avec `1 + CountRows(Breakpoints) − CountIf(Breakpoints; Value >= Width)`, toutes les valeurs du tableau s'expliquent (1087 → 2 car seuls 1800 et 2400 sont ≥ 1087). Une app téléphone neuve a `[1200; 1800; 2400]` (voir plus bas) : le premier seuil de l'app de test (983) a donc été modifié, origine inconnue.
- `Size` et `Orientation` n'apparaissent pas dans la liste des propriétés de l'écran du volet (`BackgroundImage` … `OnVisible`, `Width`) : formules par défaut toujours illisibles.
- Non fait : balayage sous la largeur minimale de fenêtre de Chrome (`App.Width` ≈ 550 à 1087 selon l'app), donc `MinScreenWidth` non testé.

**Défauts par type d'app** (apps neuves créées par le portail, non enregistrées) :

| Type | `SizeBreakpoints` | `MinScreenWidth` | `MinScreenHeight` | Conception |
|---|---|---|---|---|
| Tablette | `[600; 900; 1200]` | 320 | 320 | Fixe, Paysage, 16:9, 1366 × 768, rapport verrouillé |
| Téléphone | `[1200; 1800; 2400]` | 640 | 640 | Portrait (640 × 1136) |
| Web | non créable | | | `form-factor=web` retombe sur un écran téléphone |

- Code source de l'écran (« Afficher code ») : seulement `LoadingSpinnerColor`. `Width`, `Height`, `Size` et `Orientation` ne sont **pas** écrits dans le `.pa.yaml`, ni dans le volet de propriétés.

**Balayage tablette** (app neuve passée en Réactif, preview Studio, libellé `App W×H | Ec W×H S<Size> <orientation>`, hauteur 592) :

| App.Width | Size | Orientation |
|---|---|---|
| 550 | 1 | vertical |
| 589, 591 | 1 | vertical |
| 592 (carré 592 × 592) | 1 | horizontal |
| 593 – 599 | 1 | horizontal |
| **600** | **1** | horizontal |
| 601 – 639 | 2 | horizontal |
| 683 – 900 | 2 (**900 → 2**) | horizontal |
| 902 – 1199 | 3 | horizontal |
| **1200** | **3** | horizontal |
| 1201 – 1480 | 4 | horizontal |

- Égalité au seuil : `Size` reste du côté inférieur (600 → 1, 900 → 2, 1200 → 3), cohérent avec `1 + CountRows(Breakpoints) − CountIf(Breakpoints; Value >= Self.Width)`.
- Orientation : écran carré → horizontal ; vertical seulement si `Width < Height` strictement, cohérent avec la formule.
- `Ec` égal à `App` partout (au-dessus de `MinScreenWidth`). `App.Width` ≈ 1,1 × largeur de fenêtre (facteur d'affichage du poste), valeurs exactes obtenues en faisant varier la fenêtre d'un pixel.

## N9 — Ligne recréée par `Patch`

Schéma de `Projet pp` (préfixe `pptst_`) : `Statut` (Option : Brouillon, Actif, Clôturé, En pause ; **choix par défaut : Aucun**), `Budget` (Devise ; pas de « Montant »), propriétaire système (colonne `Propriétaire`), `Date de début`, `Nom`, etc.

Banc (preview Studio, boutons temporaires supprimés ensuite) : semis de `rel_R1` avec `Nom`, `Budget = 1234` et `Statut = Actif`, puis `R9 base`, `R9 remove`, `R9 patch` (`Patch(base; {Nom: "rel_R1 patch"})`). Lecture par un libellé `Concat(Filter('Projets pp'; …))`, donc la table relue côté serveur, pas la ligne dans l'interface Dataverse.

- Après le semis : `rel_R1 B=1234 S=Actif`.
- Après `remove` : la ligne a disparu.
- Après `patch` : ligne recréée `rel_R1 patch` avec **`Budget` vide et `Statut` vide** (les valeurs de la ligne d'origine ne sont pas reprises) ; `Date de début` vide aussi (comme au relevé R9).
- Conclusion : la recréation n'écrit que les changements et la clé, conforme à `Merged`. `Statut` et `Budget` n'ont pas de valeur par défaut, donc « vide » et « défaut » ne s'y distinguent pas ; la colonne `Actif` (défaut Oui) tranche : **le défaut de la colonne est appliqué** à une colonne absente de la ligne recréée.
- **Propriétaire** : lu dans la réponse du `PATCH` (voir plus bas) : `# dev`, l'utilisateur qui écrit. Le nom Power Fx de la colonne n'a pas été trouvé (`Owner` et `Propriétaire.'Nom complet'` refusés), la lecture vient du réseau.
- Requêtes réseau (player, clic sur `R9 patch` après semis, base et remove ; relevé par l'utilisateur dans l'onglet Réseau, charge utile des lots `$batch`) : l'écriture est **un seul `PATCH pptst_ppprojets`**, **sans en-tête `If-Match`**, avec `Prefer: return=representation,odata.include-annotations=*` et le corps `{"pptst_nom":"rel_R1 patch"}` (seul le champ modifié). L'URL contient la clé : `PATCH pptst_ppprojets(f550dd5f-84db-f111-84e8-70a8a5b3630a)` (confirmé par l'utilisateur ; le premier collage avait perdu `(…) `). Statut HTTP de la réponse non relevé.
- Réponse du `PATCH` (`return=representation`, corps JSON de la ligne) : `createdon` = `modifiedon` = 2026-11-08T14:55:07Z, donc la ligne a été **créée** par ce `PATCH` (upsert sur une clé absente, sans `If-Match`) avec la même clé que dans l'URL. Colonnes non envoyées : `pptst_statut`, `pptst_budget`, `pptst_datedebut`, `pptst_taux`, `pptst_priorite`, `pptst_notes`, etc. à `null` ; **`pptst_actif` à `true` (valeur par défaut de la colonne, appliquée)** ; colonnes calculées recalculées (`pptst_fxtexte` = `rel_R1 patch!`, `pptst_fxlibelle`, `pptst_fxdecimal` = 0, `pptst_fxentier` = 0, `pptst_fxbooleen` = false). Propriétaire (`_ownerid_value`) et créateur = `# dev`, l'utilisateur qui écrit : le corps n'envoie pas `ownerid`, donc c'est le défaut de la plateforme, pas une reprise de la ligne d'origine ; non distinguable ici car la ligne d'origine avait le même propriétaire. `statecode` 0, `statuscode` 1.
- Relectures déclenchées par l'écriture, 4 autres `$batch` : galeries `GET pptst_ppprojets?$filter=startswith(pptst_nom,'rel_')&$select=pptst_nom,pptst_ppprojetid&$count=true` avec `odata.maxpagesize=100` (une avec `$orderby=pptst_nom asc`), comptage `$apply=filter(startswith(pptst_nom,'rel_R1'))/aggregate($count as result)`, et la liste `rel_R1` (`$select=pptst_datedebut,pptst_nom,pptst_ppprojetid`, `maxpagesize=2000`). Les relectures de galerie ne demandent que la première page de 100.
- Écriture de `Statut` : `'Statut (Projets pp)'.Actif` accepté dans `Patch`, `LookUp(Choices(…); Value = …)` refusé.

## État laissé

- `Projets pp` contient **301 lignes** (`rel_001`…`rel_300` et `rel_R1 patch`). `Clean` les supprime.
- App publiée 3 fois : 14:52 (état d'origine, Réactif), 14:57 (Fixe, pour N6), 14:59 (retour en Réactif). Réglages d'affichage rétablis (rapport non verrouillé, orientation verrouillée). Le bouton `Refresh` de test (N2) a été supprimé avant la première publication.

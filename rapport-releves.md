# Rapport de relevés

Faits : R1 à R9, avec des limites notées dans chaque section. Non faits ou non déterminés : listés en fin de rapport.

## Méthode et limites

- App « Essai Nouvelle App » (gd-dev), écrans ajoutés `Screen4` (R1 à R6) et `Screen7` (R7 à R9). Contrôles créés par collage de YAML dans Studio (ctrl+V sur le canvas), publiés, lus dans le player de bureau (Chrome, zoom 100 %).
- Studio et le player tournent dans des iframes d'un autre domaine : le DOM n'est pas lisible. Toutes les mesures viennent de captures d'écran (précision d'environ 1 px), de valeurs affichées par des libellés de l'app, et d'horodatages (`Date` de la page contre `Now()` de l'app, même machine).
- Une publication met 1 min 30 à 3 min à apparaître dans le player.
- La fenêtre a pu être redimensionnée par l'outil pendant la première moitié de la session ; ensuite elle est restée figée (maximisée, 1912 × 867). Les mesures qui demandent plusieurs tailles de fenêtre sont donc incomplètes (R2, R6).
- Valeurs en px CSS de la fenêtre (`innerWidth` × `innerHeight`, lus par script). 48 px de barre violette en haut du player. La bannière « Developer environment » du player recouvre les 32 premiers px de l'app.
- Table utilisée : `Projets pp` (`pptst_ppprojet`, gd-dev), colonnes `Nom` et `Date de début`. Seules des lignes dont le `Nom` commence par `rel_` ont été créées, puis supprimées (vérifié : le filtre `rel_` renvoie 0 ligne). SharePoint non testé.

## R1 — Zone de notifications (`ShowStatusBar`)

- **Conditions** : player, 2026-11-08, réglage « zone de notifications de l'appareil mobile » désactivé puis activé ; Réactif puis Fixe (ratio et orientation verrouillés, portrait).
- **Mesures** :

| Layout | Notifications | Fenêtre (px) | Libellé | Rectangle (0, 0, 100 × 100) |
|---|---|---|---|---|
| Réactif | désactivé | 1003 × 865 | App 2005 × 1633 · Écran 2005 × 1633 | collé sous la barre violette (y = 48) |
| Réactif | désactivé | 493 × 726 | App 985 × 1355 · Écran 985 × 1355 | idem |
| Réactif | activé | 776 × 726 | App 1551 × 1355 · Écran 1551 × 1355 | idem |
| Fixe | activé | 776 × 726 | App 640 × 1136 · Écran 640 × 1136 | idem, à l'échelle de l'app |

- **Réponses** :
  - Q1.1 : aucune bande dans le player de bureau avec le réglage activé. Non déterminé sur mobile (le réglage vise l'appareil mobile).
  - Q1.2 : non, `App.Height` ne change pas : Réactif activé à 776 × 726 donne 1355, comme désactivé à 493 × 726. Fixe : 1136 dans tous les cas.
  - Q1.3 : le Rectangle en `Y = 0` est visible tout en haut de l'app, rien ne le cache.
- **Imprévus** : pas de mesure dans le preview de Studio, ni de Fixe avec le réglage désactivé.

## R2 — Mise à l'échelle de l'app dans la fenêtre

- **Conditions** : player, Fixe 640 × 1136, notifications activées. Rectangles de 100 × 100 en (0, 0) et (540, 1036). Chaque taille mesurée après rechargement de la page.
- **Mesures, ratio verrouillé** :

| Fenêtre (px) | Zone app visible (px) | Échelle | Bandes | Rectangle bas-droit |
|---|---|---|---|---|
| 776 × 726 | x 197 → 579, y 48 → 726 | 0,597 (678 / 1136) | grises, gauche et droite, égales | dans le coin bas-droit |
| 492 × 726 | x 55 → 437, y 48 → 726 | 0,597 | grises, gauche et droite | idem |
| 492 × 826 | x 27 → 465, y 48 → 826 | 0,685 (778 / 1136) | grises, gauche et droite | idem |
| 1376 × 526 | x 553 → 823, y 48 → 526 | 0,42 (478 / 1136) | grises, 553 px de chaque côté | idem |
| 492 × 926 | x 0 → 492, y 48 → ~921 | 0,769 (492 / 640) | pas de bande latérale, ~5 px en bas | idem |

- **Mesure, ratio non verrouillé** (une seule taille, 492 × 974) : l'app remplit toute la fenêtre, sans bande. Le Rectangle du coin bas-droit mesure 77 × 82 px (au lieu de carré) : échelle 0,769 en x et 0,815 en y.
- **Mesure en Réactif** : `App.Width` = 2 × `innerWidth` − 1 (2005 pour 1003, 985 pour 493, 1551 pour 776, 983 pour 492, 3823 pour 1912) ; `App.Height` = 2 × (`innerHeight` − 48) − 1. Un rectangle de 100 × 100 est affiché à 50 × 50 px.
- **Réponses** :
  - Q2.1 : réduction uniforme sur le côté le plus contraignant (hauteur dans les cas 1 à 4, largeur dans le 5), avec des bandes. Ni étirement ni rognage.
  - Q2.2 : étirement non uniforme, l'app remplit la fenêtre sans bande (une seule taille mesurée, de ratio proche de celui de l'app : écart de 6 % entre les échelles x et y).
  - Q2.3 : centrée horizontalement. Bandes gris foncé uni (environ `#505050`, à l'œil sur capture).
  - Q2.4 : non. En Réactif, 1 px de conception = 0,5 px affiché (`App.Width` vaut le double de la largeur de fenêtre).
  - Q2.5 : non déterminé (fenêtre non redimensionnable pendant ce relevé). Observation : en Fixe, redimensionner la fenêtre sans recharger ne change pas l'échelle (0,597 conservée après passage de 776 × 726 à 1376 × 526 puis 492 × 726 ; barres de défilement).
- **Imprévus** : en Fixe, l'échelle n'est calculée qu'au chargement de la page, pas au redimensionnement (2 redimensionnements observés).

## R3 — Rendu de `DisplayMode.View`

- **Conditions** : player, Fixe. Label, Classic/Button et Classic/TextInput avec `Fill`, `Color`, `BorderColor`, `BorderThickness = 4` distincts, et des `Disabled*` différents, `HoverFill` sur le bouton et le champ. Lecture à l'œil sur captures zoomées.
- **Mesures** :

| Contrôle | Edit | View | Disabled |
|---|---|---|---|
| Label | fond rose, texte rouge, bordure bleue épaisse | fond rose, texte rouge, **pas de bordure** | fond blanc, texte gris, bordure grise |
| Button | jaune, texte violet, bordure bleue épaisse | jaune, texte violet, **pas de bordure** | cyan (`DisabledFill`), texte gris (`DisabledColor`), bordure verte (`DisabledBorderColor`) |
| TextInput | fond vert clair, texte bleu, bordure violette | fond vert clair, texte bleu, **pas de bordure** | cyan, texte gris, bordure verte |
| Survol | bouton : orange (`HoverFill`) ; champ : jaune (`HoverFill`) ; label : rien | rien ne change | rien ne change |

- **Réponses** :
  - Q3.1 : en `View`, les couleurs de remplissage et de texte sont celles du mode normal (pas de couleurs `Disabled*`) et la bordure n'est plus dessinée. Aucune atténuation d'intensité visible. Curseur : non déterminé (non visible sur capture).
  - Q3.2 : `View` garde `Fill` et `Color` et masque la bordure ; `Disabled` applique `DisabledFill`, `DisabledColor` et `DisabledBorderColor` (bordure visible). Le Label disabled perd son fond et passe en gris.
  - Q3.3 : le survol ne change rien en `View` ni en `Disabled`.

## R4 — Délai de `DelayOutput`

- **Conditions** : player, Classic/TextInput `DelayOutput = true`. Une minuterie de 50 ms échantillonne `Text` et note l'heure (`Now()`) de chaque changement ; l'heure de la frappe vient de la page (`Date`), ±20 ms.
- **Mesures** (écart entre dernière frappe et changement de `Text`) :

| Essai | Frappes | Écart |
|---|---|---|
| 1 | 1 caractère | 0,55 s |
| 2 | 1 caractère | 0,64 s |
| 3 | 1 caractère | 0,52 s |
| 4 | 2 caractères espacés de 0,15 s | un seul changement, 0,59 s après la dernière, avec les deux caractères |
| 5 | 2 caractères espacés de 0,4 s | un seul changement, 0,61 s après la dernière, avec les deux caractères |
| 6 | 2 caractères à 12 ms | 0,53 s |
| 7 | 2 caractères à 12 ms | 0,06 s (anormal) |
| 8 | 6 caractères à 12 ms | 0,05 s (anormal) |

- **Réponses** :
  - Q4.1 : environ 0,5 s après la dernière frappe (0,51 à 0,65 s mesurés, qui incluent le pas de 50 ms de l'échantillonneur et la latence d'envoi des touches).
  - Q4.2 : oui, le délai repart à chaque frappe : deux frappes à 0,15 s puis 0,4 s d'écart donnent un seul changement. Les essais 7 et 8 (frappes à 12 ms) donnent un changement quasi immédiat, ce que je n'explique pas.
- **Imprévus** : `OnChange` ne s'est pas déclenché pendant la saisie (un compteur incrémenté dans `OnChange` restait vide alors que `Text` avait changé, dans les 2 s qui suivaient).

## R5 — Taille d'une icône classique dans sa boîte

- **Conditions** : player, `Icon.Add` en 40 × 40, 80 × 40 et 40 × 80, marges à 0 puis à 10, fond rose et bordure noire pour voir la boîte. Mesures sur captures à l'échelle 0,77.
- **Mesures** : marges 0 : le signe « + » occupe environ 78 % du plus petit côté de la boîte. Marges 10 : même rapport, appliqué à la boîte moins les marges. Dans une boîte non carrée, le signe a la même taille que dans la boîte carrée correspondante (plus petit côté), centré dans la longueur.
- **Réponses** :
  - Q5.1 : le dessin suit la boîte moins les marges, mais ne la remplit pas à 100 % : le glyphe `Add` a une marge propre d'environ 11 % de chaque côté.
  - Q5.2 : oui, le dessin prend le plus petit côté et il est centré.

## R6 — Tailles d'écran

- **Conditions** : Studio (propriétés et formules) et player, app existante (pas neuve), lue en Fixe puis Réactif.
- **Mesures** :
  - `App.SizeBreakpoints` = `[1200; 1800; 2400]`, `App.MinScreenWidth` = 640, `App.MinScreenHeight` = 640.
  - `Screen4.Width` = `Max(App.Width; App.MinScreenWidth)`, `Screen4.Height` = `Max(App.Height; App.MinScreenHeight)` (Fixe ; `Width` relu en Réactif, identique).
  - `App.Size` n'existe pas (erreur de formule). `Screen4.Size` et `Screen4.Orientation` existent mais n'apparaissent pas dans la liste des propriétés de l'écran.
  - Lecture dans le player : `App 983 × 1851 · Écran 983 × 1851 · Size 1 · vertical` (seuils par défaut). Avec `SizeBreakpoints = [983; 1800; 2400]` : `Size 1` à la largeur 983. Avec ce même réglage et la fenêtre maximisée : `App 3823 × 1637 · Size 4 · horizontal`.
- **Réponses** :
  - Q6.1 : voir ci-dessus (valeurs lues dans les propriétés de l'app, pas dans une app neuve).
  - Q6.2 : `Width` et `Height` : formules ci-dessus, les mêmes en Fixe et en Réactif. `Size` et `Orientation` : formules non lues (propriétés non listées).
  - Q6.3 : non déterminé (code source de l'écran non ouvert).
  - Q6.4 : `Size` vaut 1 sous le premier seuil, et 1 à largeur égale au premier seuil (comparaison stricte, une seule mesure) ; 4 au-delà du troisième. `Orientation` : `vertical` quand la hauteur dépasse la largeur, `horizontal` sinon. Non mesuré : largeur sous `MinScreenWidth`, valeurs 2 et 3 de `Size`.

## R7 — Sélection d'une galerie quand l'enregistrement sélectionné disparaît

- **Conditions** : player, `Items = Sort(Filter(Table, StartsWith(Nom, "rel_")), Nom)` sur `Projets pp` et `Sort(colR, Nom)` sur une collection, lignes `rel_A` à `rel_E`, libellés `Gallery.Selected.Nom`.
- **Mesures** :

| Cas | Dataverse | Collection |
|---|---|---|
| B sélectionné, suppression de B et renommage de C en Z dans la même action (liste devenue A, D, E, Z) | `rel_A` | `rel_A` |
| E (dernier) sélectionné, suppression de E (liste A à D) | vide | `rel_D` |

- **Réponses** :
  - Q7.1 : la sélection va sur la première ligne (`rel_A`), ni sur la ligne à la même position (D) ni sur l'enregistrement suivant (Z), pour la table et pour la collection.
  - Q7.2 : collection : nouvelle dernière ligne (`rel_D`). Dataverse : plus aucune sélection (`Selected.Nom` vide), relevé stable 3 s après.
  - Q7.3 : oui, une différence : Q7.2 (dernière ligne) donne `rel_D` en collection et vide sur Dataverse ; Q7.1 donne le même résultat.

## R8 — Chargement d'une galerie par paquets

- **Conditions** : player, galerie sur `Projets pp` (Dataverse) avec 300 lignes `rel_001` à `rel_300`, `Items = Filter(Table, StartsWith(Nom, TextInput.Text))`, libellé `CountRows(Gallery.AllItems)`. SharePoint non testé.
- **Mesures** : au chargement : 100. Après défilement jusqu'aux dernières lignes chargées : 200 (observé entre `rel_076` et `rel_098`), puis 300 (observé vers `rel_192`). Recherche : taper « 0 » après `rel_` donne 99, puis l'effacer donne 100.
- **Réponses** :
  - Q8.1 : Dataverse : oui, 100 d'abord, puis 100 de plus en approchant de la fin (200, puis 300). SharePoint : non déterminé.
  - Q8.2 : le chargement repart à 100 quand `Items` change (100 après effacement, au lieu de 300 conservés). Même question sur SharePoint : non déterminé.

## R9 — Ligne recréée par `Patch`

- **Conditions** : player, `Projets pp`, ligne `rel_R1` avec `Date de début` = 2026-01-15. Colonnes `Montant` et `Statut` absentes de cette table : testé avec `Nom` et `Date de début`. Propriétaire non relevé.
- **Mesures** : après `Set(base, LookUp(...))`, `Remove(Table, base)`, `Patch(Table, base, {Nom: "rel_R1 patch"})` : une ligne existe, `Nom = rel_R1 patch`, `Date de début` vide, `Errors(Table)` vide.
- **Réponses** :
  - Q9.1 : l'écriture réussit : la ligne est recréée, sans erreur.
  - Q9.2 : la colonne modifiée prend le changement ; `Date de début` n'est pas reprise de la base (vide). Autres colonnes (propriétaire, etc.) : non relevées.

## Non faits ou non déterminés

- R1 : Studio (preview), mobile, Fixe avec le réglage désactivé, deux tailles en Réactif avec le réglage activé.
- R2 : Q2.5 (suivi en direct de `App.Width`), ratio non verrouillé à plusieurs tailles.
- R3 : curseur.
- R6 : Q6.3, formules de `Size` et `Orientation`, valeurs 2 et 3 de `Size`, largeur sous `MinScreenWidth`.
- R8 : SharePoint.
- R9 : colonnes `Montant` et `Statut` (absentes), propriétaire.
- Corrections pour la fiche : `App.Size` n'existe pas (c'est `Screen.Size`) ; `MinScreenWidth` et `MinScreenHeight` valent 640 dans cette app.

## État de l'app laissé

- Disposition Réactif, ratio non verrouillé (il ne s'applique qu'en Fixe), orientation verrouillée portrait, zone de notifications activée.
- `App.StartScreen` = `Screen4` (valait `Screen5`). `App.SizeBreakpoints` = `[983; 1800; 2400]` (valait `[1200; 1800; 2400]`).
- Écrans ajoutés : `Screen4` (contrôles de test, minuterie de 50 ms), `Screen7` (galeries et boutons de test). Écrans d'origine intacts.
- Table `Projets pp` : aucune ligne `rel_` restante.

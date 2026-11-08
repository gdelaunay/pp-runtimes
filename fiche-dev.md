# Fiche de relevés — Power Apps Studio et player

Le runtime et le front font certaines choses par déduction, sans mesure contre Power Apps. Cette fiche sert à deux personnes :

- **Partie 1, pour qui fait les relevés** : des instructions autonomes, sans besoin du code. Elle produit un rapport.
- **Partie 2, pour qui développe ensuite** : à quoi correspond chaque relevé dans le code, et ce qui change selon le résultat du rapport.

La fiche est supprimée quand tous les relevés sont faits et intégrés.

---

## Partie 1 — Relevés

### Cadre

- **Environnements**
  - Dataverse : gd-dev (`https://dev-gd.crm12.dynamics.com`). Créer une table dédiée aux relevés et ne jamais écrire dans les tables existantes.
  - SharePoint : GOULWEN-DEV (`https://syd-sandbox-gd.crm12.dynamics.com`), uniquement dans la solution `PPRuntimeTests`. La liste `test_transformation_Voitures` (site SharepointSandbox-Goulwen) peut être lue, écrite et vidée librement.
- **App** : une app canvas de test, « Releves », créée pour l'occasion. Les réglages d'affichage (Paramètres → Affichage) changent d'un relevé à l'autre : les noter à chaque mesure.
- **Où observer** : le preview de Studio, **et** le player de l'app publiée, sauf mention contraire. Navigateur de bureau, zoom à 100 %.
- **Comment mesurer** : les DevTools du navigateur (styles calculés, `getBoundingClientRect()` d'un élément, bande mesurée en px). Pour un délai : un enregistrement d'écran à 60 i/s, ou l'onglet Performance.
- **Règle** : noter ce qui est observé, sans l'interpréter ni l'arrondir à une hypothèse. Une question restée sans réponse s'écrit « non déterminé », avec la raison.

### Rapport attendu

Un fichier `rapport-releves.md` à la racine du dépôt, avec une section par relevé (`## R1`…), sur ce gabarit :

```markdown
## R1 — <titre>

- **Conditions** : Studio ou player, taille de fenêtre, réglages d'affichage, date.
- **Mesures** : un tableau, une ligne par configuration mesurée, valeurs brutes (px, ms, texte affiché).
- **Réponses** : Q1.1 : … ; Q1.2 : … (une phrase chacune, ou « non déterminé : <raison> »).
- **Imprévus** : tout ce qui ne colle pas aux questions (optionnel).
- **Captures** : chemins des fichiers (optionnel).
```

### R1 — Zone de notifications (`ShowStatusBar`)

- **Q1.1** : quelle hauteur en px a la bande affichée au-dessus de l'app quand le réglage est activé ? Est-elle fixe, ou varie-t-elle avec la taille de fenêtre ?
- **Q1.2** : `App.Height` et la hauteur de l'écran diminuent-elles de la hauteur de la bande ?
- **Q1.3** : un contrôle en `Y = 0` est-il sous la bande, ou caché par elle ?
- **Préparer** :
  - Un Rectangle en `X = 0, Y = 0, 100 × 100`.
  - Un libellé : `="App " & App.Width & " × " & App.Height & " · Écran " & Screen1.Width & " × " & Screen1.Height`.
- **Mesurer** :
  - Réglage « zone de notifications de l'appareil » (Paramètres → Affichage) désactivé, puis activé.
  - Chaque fois, en layout Fixe (« Mettre à l'échelle » activé) puis Réactif (désactivé), à deux tailles de fenêtre.
  - Relever la hauteur de la bande, la position du Rectangle et le texte du libellé.

### R2 — Mise à l'échelle de l'app dans la fenêtre

- **Q2.1** : en Fixe, ratio verrouillé, quand la fenêtre n'a pas le ratio de l'app : réduction uniforme avec des bandes, étirement, ou rognage ?
- **Q2.2** : même question, ratio non verrouillé.
- **Q2.3** : l'app est-elle centrée dans la fenêtre, ou collée en haut à gauche ? De quelle couleur sont les bandes éventuelles ?
- **Q2.4** : en Réactif, l'app est-elle à l'échelle 1 (1 px de conception = 1 px affiché) ?
- **Q2.5** : en Réactif, pendant qu'on redimensionne la fenêtre en continu, `App.Width` suit-elle en temps réel, ou seulement à la fin du geste ? Avec quel délai approximatif ?
- **Préparer** :
  - App Fixe en 640 × 1136, deux Rectangles de 100 × 100 : l'un en `X = 0, Y = 0`, l'autre en `X = 540, Y = 1036` (coin bas-droit).
  - Pour Q2.5 : passer en Réactif et ajouter un libellé `=App.Width & " × " & App.Height`.
- **Mesurer** :
  - Ratio verrouillé, puis non. À trois tailles de fenêtre (plus étroite que l'app, plus large, même ratio), relever la position et la taille affichées des deux Rectangles.
  - Pour Q2.5, enregistrer l'écran pendant un redimensionnement lent.

### R3 — Rendu de `DisplayMode.View`

- **Q3.1** : en `View`, qu'est-ce qui change par rapport à `Edit` : couleurs (texte, fond, bordure), opacité, curseur ?
- **Q3.2** : quelle différence visible entre `View` et `Disabled`, pour chacun des trois contrôles ?
- **Q3.3** : le survol change-t-il quelque chose en `View` ? En `Disabled` ?
- **Préparer** :
  - Un Label, un Classic/Button et un Classic/TextInput, avec `Fill`, `Color` et `BorderColor` bien distincts, et des `Disabled*` différents encore.
  - Leur `DisplayMode` piloté par une variable que trois boutons mettent à `Edit`, `View` et `Disabled`.
- **Mesurer** : dans chaque mode, les styles calculés de chaque contrôle (couleur, fond, bordure, opacité, curseur), au repos puis au survol. Player d'abord.

### R4 — Délai de `DelayOutput`

- **Q4.1** : avec `DelayOutput` vrai, combien de temps après la dernière frappe `Text` change-t-il ?
- **Q4.2** : le délai repart-il à chaque frappe ? Si on tape en continu plus vite que le délai, `Text` reste-t-il inchangé jusqu'à la pause ?
- **Préparer** : un Classic/TextInput à `DelayOutput` vrai, et un libellé `=TextInput1.Text`.
- **Mesurer** :
  - Taper un caractère et filmer à 60 i/s ; compter les images entre la frappe et le changement du libellé. Recommencer cinq fois.
  - Taper ensuite un caractère toutes les 300 ms pendant 3 s, et noter si le libellé change avant la fin.
  - Player.

### R5 — Taille d'une icône classique dans sa boîte

- **Q5.1** : le dessin de l'icône remplit-il la boîte du contrôle moins ses marges (`PaddingTop/Bottom/Left/Right`) ?
- **Q5.2** : dans une boîte non carrée, le dessin prend-il le plus petit côté ? Est-il centré ?
- **Préparer** : un Classic/Icon (`Icon.Add`) en 40 × 40, 80 × 40 et 40 × 80, marges à 0, puis à 10 partout.
- **Mesurer** : la boîte du contrôle et celle du dessin (le `svg` ou son tracé), position et taille. Player.

### R6 — Tailles d'écran

- **Q6.1** : dans une app neuve, quelles valeurs par défaut ont `App.SizeBreakpoints`, `App.MinScreenWidth` et `App.MinScreenHeight` ?
- **Q6.2** : quelles formules par défaut ont `Width`, `Height`, `Size` et `Orientation` d'un écran ? Les mêmes en Fixe et en Réactif ?
- **Q6.3** : ces formules par défaut sont-elles écrites dans le code source de l'écran (clic droit → « Afficher le code », ou `.pa.yaml`), ou seulement visibles dans le volet des propriétés ?
- **Q6.4** : que valent `App.Size` et `Screen1.Size` de part et d'autre de chaque seuil ?
- **Préparer** :
  - App neuve en Réactif.
  - Un libellé : `="App " & App.Width & " · Size " & App.Size & " · Écran " & Screen1.Width & " × " & Screen1.Height & " · Size " & Screen1.Size & " · " & Screen1.Orientation`.
- **Mesurer** :
  - Recopier les formules du volet des propriétés (Q6.1, Q6.2) et le code source de l'écran (Q6.3).
  - Relever le libellé à des largeurs de fenêtre juste en dessous et juste au-dessus de chaque seuil, plus une largeur inférieure à `MinScreenWidth`, et une hauteur supérieure puis inférieure à la largeur.
  - Refaire Q6.2 en Fixe.

### R7 — Sélection d'une galerie quand l'enregistrement sélectionné disparaît

Deux règles possibles : la sélection passe à **la ligne à la même position**, ou à **l'enregistrement qui suivait**. D'habitude, c'est le même. Les cas ci-dessous les départagent.

- **Q7.1** : on supprime l'enregistrement sélectionné et, dans la même action, l'enregistrement suivant change de place dans le tri. Où va la sélection ?
- **Q7.2** : on supprime le dernier enregistrement alors qu'il est sélectionné. Où va la sélection ?
- **Q7.3** : mêmes résultats sur une collection et sur une table Dataverse ?
- **Préparer** :
  - Une table de relevés sur gd-dev, colonne `Nom` remplie avec A, B, C, D, E.
  - Une galerie `Items = Sort(Table, Nom)` et un libellé `=Gallery1.Selected.Nom`.
  - Même galerie sur une collection : `ClearCollect(col, …)` des mêmes lignes.
- **Mesurer** :
  - Q7.1 : sélectionner B, puis un bouton `Remove(Table, LookUp(Table, Nom = "B")); Patch(Table, LookUp(Table, Nom = "C"), {Nom: "Z"})`. Si on reste à la même position, la sélection va sur D ; si on suit l'enregistrement suivant, elle va sur Z.
  - Q7.2 : sélectionner le dernier, puis le supprimer.
  - Relever le libellé après chaque action. Remettre les données entre deux essais.

### R8 — Chargement d'une galerie par paquets

- **Q8.1** : une galerie sur une liste SharePoint de plus de 250 éléments charge-t-elle d'abord 100 lignes, puis 100 de plus en approchant de la fin ?
- **Q8.2** : quand `Items` change (texte de recherche modifié), le chargement repart-il à 100 lignes, ou garde-t-il ce qui était déjà chargé ? Même question sur Dataverse.
- **Préparer** :
  - La liste `test_transformation_Voitures` complétée à plus de 250 éléments ; sur gd-dev, la table de relevés aussi.
  - Une galerie `Items = Filter(Source, StartsWith(Title, TextInput1.Text))` (colonne `Nom` sur Dataverse).
  - Un libellé `=CountRows(Gallery1.AllItems)`.
- **Mesurer** :
  - Le libellé au chargement, puis après chaque défilement jusqu'en bas, jusqu'à 300.
  - Ensuite, taper une lettre dans la recherche, l'effacer, et relire le libellé, sans faire défiler.

### R9 — Ligne recréée par `Patch`

- **Q9.1** : quand on fait `Patch(Table, enregistrement, {changements})` alors que la ligne a été supprimée entre-temps, l'écriture réussit-elle (la ligne est recréée) ou échoue-t-elle ? Avec quel message ?
- **Q9.2** : si elle est recréée, quelles colonnes reprennent les valeurs de l'enregistrement de base, lesquelles sont vides, et lesquelles prennent les changements ?
- **Préparer** : une table de relevés sur gd-dev avec `Nom`, `Montant` et `Statut` (choix) ; une ligne R1 entièrement remplie.
- **Mesurer** :
  - Un bouton `Set(base, LookUp(Table, Nom = "R1"))`, un autre `Remove(Table, base)`, un troisième `Patch(Table, base, {Montant: 99})`.
  - Les lancer dans l'ordre, puis lire la ligne dans Dataverse (toutes les colonnes, propriétaire compris) et `Errors(Table)`.

---

## Partie 2 — Pour le développeur

Point de départ : `rapport-releves.md`. Pour chaque relevé, le **comportement relevé** va dans `canvas/docs/support.md`, l'**avancement** dans `canvas/ROADMAP.md` et le **détail de mise en œuvre** dans la doc du module (`canvas/docs/frontend/`, `canvas/docs/engine/`). Les mentions « déduit », « approché » et « à relever » disparaissent, le relevé est retiré de la fiche, et la fiche est supprimée une fois vide.

| Relevé | Correspond à | Aujourd'hui |
|---|---|---|
| R1 | zone `ShowStatusBar` (ROADMAP 4.2) | drapeau publié dans le champ `app`, rien de rendu |
| R2 | échelle de la sous-fenêtre (ROADMAP, Pièges) | `fit` / `center` dans `scale.ts`, `resize` après 150 ms dans `frame.tsx` |
| R3 | `DisplayMode` (`support.md#rendu`) | `View` : opacité 0,6 arbitraire dans `chromeStyle` (`style.ts`) |
| R4 | rythme de la saisie | 500 ms, repris à chaque frappe (`controls.tsx`, `input.ts`) ; `protocol.md` dit « ~0,5 s » |
| R5 | `Classic/Icon` | svg à `min(largeur, hauteur)` moins les marges, centré (`IconView`) |
| R6 | tailles d'écran (ROADMAP, À combler) | `App.Size`, `Screen.Size`, `Screen.Orientation`, `SizeBreakpoints`, `MinScreen*` à `null` ; `Screen.Width/Height` = `App.Width/Height` (`Runtime.Layout.cs`) |
| R7 | sélection après disparition (`support.md#galeries`) | ligne à sa dernière position (`SelectedRowAsync`, `Runtime.Galleries.cs`) |
| R8 | pagination (ROADMAP, À combler) | 100 par 100 pour toute table de l'app ; jamais remis à 100 (`_loaded`, `Runtime.Controls.cs`) |
| R9 | `Patch` d'une ligne disparue (`support.md#tables`) | upsert : changements, puis champs de la base, vides sinon (`Runtime.Data.cs`) |

### Selon le rapport

- **R1** :
  - Dans tous les cas, une bande de la hauteur relevée au-dessus du canvas dans `AppFrame` (`frame.tsx`). Si l'app est mise à l'échelle sur la hauteur restante : `fit` (`scale.ts`).
  - Si `App.Height` diminue de la hauteur de la bande : la soustraire dans `AppSize` (`Runtime.Layout.cs`), et ajouter un cas à `RecalcTests.LayoutPublished`.
  - Tests front : `testdata.ts`, `render.test.tsx`, `browser.test.tsx`.
- **R2** :
  - Rien à faire si le rapport confirme : réduction uniforme quand le ratio est verrouillé, étirement sinon, centrage.
  - Sinon : `fit` / `center` et `scale.test.ts`. Le délai de Q2.5 remplace les 150 ms de `frame.tsx` (0 si le suivi est en temps réel).
  - La ligne des Pièges devient un comportement relevé dans `support.md#rendu`.
- **R3** : remplacer l'opacité de `chromeStyle` par ce qui est relevé (couleurs `Disabled*` via `tone`, curseur, survol), puis mettre à jour les cas `DisplayMode` de `style.test.ts` et `render.test.tsx`.
- **R4** :
  - La constante de `TextView` passe à la valeur relevée.
  - Si le délai ne repart pas à chaque frappe (Q4.2), le timer de `keystrokes` ne doit plus être réarmé, et le test « la pause est reprise à chaque frappe » s'inverse.
  - Mettre à jour `protocol.md`.
- **R5** : la formule de `size` dans `IconView`, et le cas « icône » de `render.test.tsx`.
- **R6** : c'est un **développement**, pas une correction. Le moteur doit :
  - publier `App.SizeBreakpoints`, `App.MinScreenWidth` et `App.MinScreenHeight` à leurs valeurs par défaut (Q6.1) ;
  - évaluer les formules par défaut de l'écran (Q6.2) quand le `.pa.yaml` ne les écrit pas (une formule écrite gagne ; Q6.3 dit si Studio les écrit) ;
  - en faire des cellules qui dépendent du layout, pour qu'elles soient republiées au `resize`.

  Tout se passe dans `Runtime.Layout.cs`, plus le typage si un type change. Tests : `RecalcTests.LayoutPublished` et `ResponsiveResize`, et un cas par seuil (Q6.4) dans `fixtures/apps/Reactive/tests/reactive.yaml`.
- **R7** :
  - Rien si c'est « même position » partout.
  - Si c'est « enregistrement suivant » : `_selected` doit retenir l'identité du suivant à la lecture, et non la seule position.
  - Si Q7.2 donne autre chose que la nouvelle dernière ligne : revoir la borne `Math.Min(selected.Row, lines.Count)`.
  - Si collection et table diffèrent (Q7.3) : brancher sur la source dans `SelectedRowAsync`.
  - Dans tous les cas, retirer « les deux règles restent à départager » de `support.md#galeries`.
- **R8** :
  - Q8.1 : rien si SharePoint pagine pareil ; sinon une exception dans `Paged` selon la source.
  - Q8.2 : si le chargement repart à 100, c'est un **développement**. Il faut remettre `_loaded[key]` à zéro quand la valeur de la cellule `Items` change, ce qui suppose de comparer la nouvelle valeur ou de s'accrocher à l'invalidation d'`Items`. Ajouter un test de recherche suivie d'une relecture du compteur.
- **R9** : l'ordre de fusion (changements, base, vides) dans le `Patch` d'une ligne disparue (`Runtime.Data.cs`) ; ou une erreur si Studio échoue (Q9.1), avec son message. Puis son test et `canvas/docs/engine/tables.md`.

**Hors relevés Studio** : l'upsert Dataverse et `Patch` / `Remove` d'une ligne introuvable sur un connecteur tabulaire se vérifient par les tests en direct (`LiveFact`, `--env`) ; c'est déjà suivi dans la ROADMAP (À combler, « Écritures à vérifier en direct »).

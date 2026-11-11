# Passation — Relevés Power Apps Studio & développement de parité

Tu reprends le développement du **runtime canvas** de `pp-runtimes`. Ta mission : **relever dans Power Apps Studio** (via Chrome) les comportements encore hypothétiques, puis **implémenter la parité** dans le moteur/front, chacun démontré par une fixture et un test.

Tu as accès à Power Apps Studio dans Chrome (outils `browser_*`). Lis d'abord la skill `pi-browser-harness` (`browser_setup` pour connecter). Ce prompt est autonome ; le dépôt est `C:/Users/Goulwen/Documents/Dev/pp-runtimes`.

---

## 1. Règles d'or (non négociables)

- **Une capacité ne se tient pour faite que si** : son comportement est **relevé** sur le player/Studio, **reproduit** dans le code, et **démontré sur une fixture + un test**. Sans relevé, on code sur hypothèse et on le marque « à relever », pas « fait ».
- **Un reste ne quitte la ROADMAP que par décision explicite.** Mets à jour `canvas/ROADMAP.md` et `canvas/docs/support.md` à chaque item terminé (doc au présent, pas d'historique).
- **Git** : commit entre chaque étape logique. **Jamais** de trailer `Co-Authored-By` ni attribution. Messages en français, style `feat(canvas): …` / `fix(canvas): …` / `docs(canvas): …`. L'utilisateur review avant push.
- **Concision** : réponses condensées, commentaires de code pertinents (pas de paraphrase), pas de sur-ingénierie.
- **Langue** : français (code, docs, commits, échanges).
- **Web** : recherche/lecture d'URL via `web_search`/`fetch_content` ; les outils `browser_*` servent à interagir avec la page (Studio).

## 2. Le projet en bref

Runtime qui exécute des canvas apps Power Apps **hors cloud Microsoft** : moteur C# réactif (Power Fx) qui pousse l'état vers un front React/Fluent v9 par WebSocket. Le front ne fait que projeter l'état du moteur (rien d'évalué côté front).

```
pp-runtimes/canvas/
  engine/            moteur C# (.NET 10)
    src/
      Loading/       AppLoader.cs (YAML→modèle), Msapr.cs (.msapr), Catalog.cs
      Typing/        AppTypes.cs, Types.cs, BrandPalette.cs (thème), CanvasLibrary.cs
      Execution/     Runtime.*.cs (partial), ImageInfo.cs (décodeur image)
      Data/          DataverseStore.cs, MemoryStore.cs, …
      Hosting/       DevSession.cs (sérialisation WebSocket), DevServer.cs
      Testing/       TestData.cs (données de test YAML)
    tests/           *.cs (xUnit) + fixtures/apps/<App>/{Src/*.pa.yaml, *.msapr, tests/data/*.yaml}
  frontend/react/    front (src/views/{classic,modern,fluent-v9}.tsx, store.ts, protocol.ts, runtime.tsx, field.ts, input.ts)
  reference/controls.json   catalogue des contrôles (inputs/outputs/nesting)
  docs/              support.md (limites de parité), engine/, frontend/, fluent-theme-calcul.md
  ROADMAP.md         « À combler » = les items ci-dessous
_upstream/themes-1…7-powerapps   exports Studio servant de base aux relevés de thème
```

**Commandes** (depuis `canvas/`) :
- Moteur : `dotnet test engine` (un test : `dotnet test engine --filter FullyQualifiedName~ImageTests`). Build : `dotnet build engine/src`.
- Front (dans `frontend/react`) : `npm test`, `npm run typecheck`, `npm run lint`, `npm run build`.
- Runtime de dev : `dotnet run --project engine/src -- dev <app>` → `http://localhost:5180` (front embarqué si `dist/` existe). Front à chaud : `node dev.mjs`.
- Tests en direct (Dataverse réel) : `--env <url>` / `PP_CANVAS_ENV` — **ne concerne pas les relevés Studio**, ne pas confondre.

**Conventions fixture** : une app de test = `engine/tests/fixtures/apps/<Nom>/` avec `Src/*.pa.yaml` (contrôles/écrans), un `.msapr` (layout, médias, schéma Dataverse), `tests/data/*.yaml` (données). Les tests chargent via `Fixtures.Load("<Nom>")`. Pour ajouter un média : éditer le zip `.msapr` (`References/Resources.json` + `Assets/Images/`). Pour une colonne Dataverse : éditer `References/DataSources.json` (`TableDefinition`→`EntityMetadata`→`Attributes`).

---

## 3. Utiliser Studio pour relever

**Maker vs Player** — distinction cruciale :
- **Studio (édition)** : panneau propriétés, barre de formule. Utile pour lire/écrire les propriétés, voir le catalogue, les thèmes, le panneau Accessibilité.
- **Player (aperçu, bouton « Lire »/Play ou F5)** : le comportement **runtime** réel. C'est là qu'on observe `OnChange`, les valeurs calculées, le rendu. L'écran du player est une **iframe** (`#fullscreen-app-host`) : pour lire son DOM avec `browser_execute_js`, cible l'iframe (voir skill).

**Méthode de relevé fiable** (à répéter pour chaque mesure) :
1. Créer/ouvrir une canvas app de test (vide, ou partir d'un export `_upstream/themes-*` pour le thème).
2. Poser le contrôle à étudier + des **`Label` témoins** dont `Text` est lié à la propriété à mesurer (ex. `=Image1.DisplayedWidth`, `=Slider1.Value`, `=App.Theme.Colors.Primary`). C'est le moyen le plus simple de lire une valeur runtime.
3. Pour le **rythme d'événements** (`OnChange`) : un `Label` lié à un compteur incrémenté dans `OnChange` (`Set(n, n+1)`), ou l'outil **Monitor** (Paramètres → Monitor) qui trace les événements. Observer pendant le geste (glissé, frappe).
4. **Lire** les valeurs en aperçu via `browser_snapshot` / `browser_execute_js` (dans l'iframe), ou capture d'écran si visuel.
5. **Consigner** le relevé : valeur exacte, conditions (taille, format, options), et ce qui est surprenant. Table markdown datée.
6. **Reproduire** : fixture + test qui assert le comportement relevé, puis code.

**Ne pas deviner** : si un accès Studio bloque (licence, environnement, contrôle indisponible), le signaler à l'utilisateur plutôt que contourner en inventant une valeur.

---

## 4. Items à relever puis développer

État actuel = ce qui est déjà codé (sur hypothèse documentée). Pour chaque item : relevés précis à faire, puis le développement qui en découle.

### 4.1 Images — mesures du contrôle `Image`

**Déjà fait** (moteur) : décodeur d'en-tête `engine/src/Execution/ImageInfo.cs` (PNG/JPEG/GIF/BMP/WebP + EXIF), mesures dans `Runtime.Images.cs` (`ImagePropertyAsync`, `ImageLayout`), résolution colonne image `{Full,Value}` dans `Runtime.Data.cs` (`ImageRecord`). Front : `views/classic.tsx` (`ImageView`, `object-fit`). Tests : `ImageTests.cs`, fixture `Runtime` (média `banniere` PNG 8×4, contrôles `imgFit/Fill/Stretch/Center`).

**Hypothèses actuelles à vérifier** :
- Boîte de contenu = `Width − PaddingLeft − PaddingRight − 2×BorderThickness` (idem hauteur).
- `Fit`=contain, `Fill`=cover, `Stretch`=fill, `Center`/`Tile`=sans échelle. Offsets = centrage `(boîte − affichée)/2`.
- `ApplyEXIFOrientation` (défaut true) : orientation EXIF 5–8 échange largeur/hauteur.
- `CalculateOriginalDimensions=false` → `OriginalWidth/Height` = **blank** (à confirmer : blank ou 0 ?).
- `EXIFOrientation` sans EXIF = **1** (à confirmer : 1 ou blank ?).

**Relevés Studio** :
1. Image **non carrée** (ex. 300×100) dans un contrôle 200×200, pour **chaque `ImagePosition`** (Fit/Fill/Stretch/Center/Tile) : relever `DisplayedWidth`, `DisplayedHeight`, `OffsetX`, `OffsetY`. Noter **signe** des offsets (Fill déborde → négatif ?) et **arrondi** (entier ? décimal ?).
2. Refaire avec `PaddingLeft/Top/…` non nuls et `BorderThickness` non nul → confirmer la **boîte de contenu exacte** (la bordure est-elle soustraite ? le padding ?).
3. Image avec **EXIF orientation 6** (quart de tour) : `OriginalWidth/Height` avec `ApplyEXIFOrientation` true puis false ; `Displayed*`/`Offset*` correspondants. Confirmer l'échange largeur/hauteur.
4. `CalculateOriginalDimensions=false` : `OriginalWidth/Height` valent-ils blank ou 0 ?
5. Image **sans EXIF** : `EXIFOrientation` = 1 ou blank ?
6. **`Sizing` des images modernes** : identifier dans Studio quel contrôle moderne porte une propriété de dimensionnement d'image (le catalogue `reference/controls.json` n'a ni contrôle Image moderne ni propriété `Sizing`). Noter son nom, ses valeurs, son effet. (Peut être `ModernCard.ImagePosition`/`ImageRatio`, `ModernAvatar`, ou un contrôle absent du catalogue.)
7. (Optionnel, en direct `--env`) colonne image Dataverse : `Full` réel vs miniature (`Value`).

**Développement qui en découle** :
- Ajuster `ImageLayout` / la boîte de contenu dans `Runtime.Images.cs` selon les relevés (offsets, arrondi, bordure/padding).
- Ajuster le gating `CalculateOriginalDimensions` / `EXIFOrientation` si blank≠hypothèse.
- Ajouter fixtures images (non carrée, EXIF) + tests `ImageTests` assertant les valeurs relevées.
- `Sizing` moderne : ajouter le contrôle/la propriété au traitement + rendu front si identified.
- Mettre à jour `support.md` (ligne `Image`) et ROADMAP.

### 4.2 `ItemDisplayText` des listes modernes

**Déjà fait** : portée par ligne sans réplication (`AppLoader.cs`, `perRow`), `ThisItemAsync` pour les listes (`Runtime.Galleries.cs`), évaluation par ligne + canal `texts` (`Runtime.Publish.cs` `ListTextsAsync`, `DevSession.cs`), front `optionText` (`views/view.ts`, `views/modern.tsx`). Tests : `ItemDisplayTextTests.cs`, fixture `ddModerne`/`ddReactif`.

**Hypothèses à vérifier** : défaut catalogue = `ThisItem.Value1` (ModernDropdown/ModernCombobox), `ThisItem.Value` (ModernRadio/ModernTabList). Le front retombe sur `itemText` (colonne `Value`, sinon 1re colonne scalaire).

**Relevés Studio** :
1. Poser un `ModernDropdown` avec `Items = Table({Value1:"a", Value2:"x"}, {Value1:"b", Value2:"y"})` (schéma moderne supposé). **Quel est le libellé affiché par défaut** (sans `ItemDisplayText` explicite) ? Confirme `Value1`.
2. Idem `ModernCombobox`, `ModernRadio`, `ModernTabList` → confirmer `Value` vs `Value1` pour chacun.
3. **Schéma réel des Items modernes** : Studio attend-il `Value1/Value2/Value3` ? Que se passe-t-il avec une table à colonnes arbitraires (`{Nom:…}`) ?
4. `ItemDisplayText` **blank** ou **en erreur** (`=1/0`) : que s'affiche-t-il ? (libellé de repli, vide, erreur ?)
5. Table **multi-colonnes** avec `ItemDisplayText` personnalisé (`=ThisItem.Value1 & " – " & ThisItem.Value2`) : confirmer le rendu par ligne.

**Développement qui en découle** :
- Si le défaut/schéma diffère : ajuster le défaut dans le catalogue/modèle et `optionText`/`itemText` (front) en conséquence.
- Gérer le cas blank/erreur selon le relevé (repli ou erreur visible).
- Fixtures + tests `ItemDisplayTextTests` avec le schéma réel.
- Mettre à jour `support.md` (lignes listes modernes) et ROADMAP.

### 4.3 Thème

**Déjà fait** : calcul de la rampe de marque porté du Theme Designer Fluent v9 (`engine/src/Typing/BrandPalette.cs`), `App.Theme` typé (`Types.cs`), thème actif via `Src/App.pa.yaml`. Doc de référence : **`docs/fluent-theme-calcul.md`** (lis-la en entier, surtout §6). Base de relevés existants : `_upstream/themes-1…7`.

**Restes (ROADMAP « Thème »)** :
- **Thèmes prédéfinis du produit** (`RedTheme`, etc.) : l'archive ne porte que leur nom ; on utilise la rampe statique Fluent faute de relevé.
- **Thèmes classiques** (`References/Themes.json`, « contrôles modernes » désactivés) : non lus.
- **`PrimaryForeground`** : règle blanc/noir par contraste WCAG, ajustée sur 6 relevés dont **un seul** cas clair → à confirmer.

**Relevés Studio** :
1. Pour **chaque thème prédéfini** (`RedTheme`, et les autres listés dans le sélecteur de thème Studio) : relever la **rampe complète des 16 teintes** `App.Theme.Colors` (`Darker70…Darker10`, `Primary`, `Lighter10…Lighter80`) + `PrimaryForeground`. Poser des Labels `=App.Theme.Colors.<teinte>` et lire en aperçu, ou inspecter le record publié. Noter les hex exacts.
2. **Thème classique** : ouvrir un export à thème classique (ex. `_upstream/themes-4-classique-corail`), relever le contenu de `References/Themes.json` (la `palette`, 71 entrées) et le **rendu** correspondant (quelles propriétés de quels contrôles sont materialisées). Confirmer que `App.Theme` n'est pas affecté.
3. **`PrimaryForeground`** : trouver/créer un thème à `Primary` **clair** (luminance > 0,179) et relever si le texte est noir ou blanc. Confirmer la règle du seuil.

**Développement qui en découle** :
- Thèmes prédéfinis : stocker les rampes relevées (comme la rampe statique `PowerAppsTheme`) dans `BrandPalette.cs`/`AppTypes.ThemeValue`, par nom de thème.
- Thèmes classiques : lire `References/Themes.json` (`Msapr.cs`) et materialiser les `styles` par contrôle (cf. doc §6).
- `PrimaryForeground` : ajuster/confirmer le seuil dans le calcul si le relevé contredit.
- Fixtures thème (étendre `tests/fixtures/apps/Themes`) + `ThemeTests`. Mettre à jour `fluent-theme-calcul.md`, `support.md`, ROADMAP.

### 4.4 Relevés de rendu (Slider, Combobox SelectMultiple, DatePicker)

**Déjà fait** (front, sur hypothèse) : `views/modern.tsx` (`ModernSliderView`, `ModernComboboxView`, `ModernDatePickerView`). Mécanique de saisie commune : `field.ts` (`useField`) + `input.ts` (`keystrokes`, rythme `DelayOutput`/`TriggerOutput`). Doc : `docs/frontend/rendering.md`.

**Relevés Studio** :
1. **`ModernSlider` — rythme d'`OnChange` pendant le glissé** : poser un Slider + Label compteur (`Set(n,n+1)` dans `OnChange`). Glisser continûment sur plusieurs crans : **un `OnChange` par cran, ou seulement au relâchement ?** Compter. (Aujourd'hui le front envoie un `input` par étape ; s'il faut la release, changer le rythme.)
2. **`ModernCombobox` en `SelectMultiple`** : sélectionner 0, 1, puis n éléments. **Quel texte s'affiche dans le champ** ? (vide, libellés joints par un séparateur, « n sélectionnés », autre ?) Relever le format exact et le séparateur. (Aujourd'hui le front n'affiche rien en multi.)
3. **`ModernDatePicker` — saisie clavier** : essayer plusieurs formats (`jj/mm/aaaa`, `mm/jj/aaaa`, `aaaa-mm-jj`, avec/sans séparateurs). Lesquels sont acceptés ? **Rythme de publication** : à chaque frappe, à la validation (Entrée), au blur ? (Un seul format essayé jusqu'ici ; c'est ce relevé qui dit si le champ date se câble sur `useField` commun ou reste à part.)

**Développement qui en découle** :
- Slider : ajuster `ModernSliderView` pour envoyer au bon rythme (per-step vs release), via `field.ts`/`input.ts` si possible.
- Combobox multi : implémenter le texte affiché dans `ModernComboboxView` selon le format relevé.
- DatePicker : si le rythme match la mécanique commune, câbler sur `useField` ; sinon documenter la spécificité. Formats acceptés → `toValue`.
- Tests front (`render.test.tsx` / `testdata.ts`) + mettre à jour `support.md` (lignes concernées, section « Non établi ») et ROADMAP.

---

## 5. Déroulé conseillé & livraison

1. **Lire** : `canvas/ROADMAP.md`, `canvas/docs/support.md`, et pour chaque item la doc liée (`fluent-theme-calcul.md`, `frontend/rendering.md`). Survole le code cité pour connaître l'hypothèse exacte.
2. **Relever d'abord** (Studio), consigner dans un fichier de relevés (ex. `canvas/docs/releves-studio.md`, table datée par item). Ne coder qu'après relevé.
3. **Implémenter** item par item : fixture → test (rouge sans le fix si bug) → code → suite verte. Commit par étape.
4. **Vérifier** : `dotnet test engine` + `npm test`/`typecheck`/`lint` (front) avant chaque commit.
5. **Mett à jour** ROADMAP/support au présent ; un item ne passe « fait » que relevé + reproduit + testé.
6. **Signaler** tout blocage d'accès Studio ou toute divergence surprenante à l'utilisateur avant de trancher.

**Priorité suggérée** : 4.4 (rendu, petit et autonome) → 4.2 (ItemDisplayText) → 4.1 (Images) → 4.3 (Thème, le plus lourd). Mais suis l'ordre que l'utilisateur indique.

Bon courage — la règle qui prime : **on ne déclare fait que ce qui est relevé, reproduit et testé.**
# Références

Sources externes sur l'exécution de Power Fx et des canvas apps, et ce que chacune établit.

## Microsoft

- [Power-Fx, discussion #384](https://github.com/microsoft/Power-Fx/discussions/384) : Power Apps utilise `Microsoft.PowerFx.Core` (le même que celui du moteur, forké depuis en `Pp.PowerFx.Core`) pour l'analyse et le typage, mais pas l'interpréteur : un backend C# interne compile les formules en JavaScript. Pas d'implémentation JS publique. Power Virtual Agents (Copilot Studio) exécute Power Fx C# en WASM.
- [Power Fx : open source](https://www.microsoft.com/en-us/power-platform/blog/2021/11/02/power-fx-open-source-now-available/) (2021) : générateur JavaScript pour Power Apps, générateur SQL pour les colonnes formule de Dataverse ; l'interpréteur C# vise les hôtes serveur.
- [microsoft/Power-Fx](https://github.com/microsoft/Power-Fx) : le moteur (MIT). `docs/overview.md` pour le comportement attendu du runtime (« *recalculates automatically* », « *always live* »), pas seulement du langage ; `docs/imperative.md` pour `Set`, `Collect` et `Patch` comme langage impératif sur des données en mémoire.

## Player Power Apps (observé)

Le JS servi par le player d'une app publiée :

- L'app est du code généré (`initappmagic`) : arbre des contrôles et métadonnées des propriétés (`__addC`, `__addCP` : type, défaut, convertisseur, catégorie données/design/comportement), écrans chargés à la demande (`screenCodegenArray`, `delayloadscreens`).
- Contrôles classiques en WinJS (`WinJS.Class.define`), propriétés réactives : `modelProperties.X.getValue()` / `setValue()`, un handler `onChangeX` par propriété.
- Sources de données en CDP : `GetRows`, `$filter`, `$apply`, `$top`, `@odata.nextLink`, opérateurs délégables, `maxGetRowsCount`.
- Drapeaux de fonctionnalités de l'app (`appPreviewFlags`) : `userdefinedtypes`, `errorhandling`, `fluentv9controlspreview`…
- Focus et noms accessibles, relevés sur une app publiée (verdicts tenus dans [support](support.md#focus-et-noms-accessibles), méthode de relevé ci-dessous) : l'anneau des classiques est la bordure d'une surcouche toujours présente (`appmagic-borderfill-container`), les contrôles portent `outline: none` et la classe `no-focus-outline` ; un `Classic/TextInput` rend `aria-label` sur son `<input>` et un `<button aria-label="Effacer la valeur">` interne, non rendu ici ; une galerie défilante est un arrêt `role="list"` avec ses lignes en `role="listitem"` (`aria-posinset`, `aria-setsize`) ; les modernes sont des composants `fui-*` réglés par tabster, avec un arrêt inerte (`data-tabster-dummy`) avant une `Toolbar` et en fin d'écran ; l'app tient dans `<iframe id="fullscreen-app-host" title="application">` et son écran en `<div class="a11y" aria-label="<nom>">` sans rôle.

### Méthode d'un relevé au player

- **Deux terrains, à toujours distinguer** : l'aperçu de Studio (<https://make.powerapps.com>, `F5` ; contrôles modernes : Paramètres → Mises à jour → « Contrôles et thèmes modernes » activé, puis rechargement de l'éditeur), et le **player publié** (app enregistrée puis partagée en lien de lecture) — la référence, ce que le runtime imite. Ils divergent déjà sur le chargement des galeries.
- **DOM** : DevTools → Éléments en ciblant l'**iframe** de l'app (clic droit sur le contrôle → Inspecter). Relever `tabindex`, `role`, `aria-*`, `lang`, la balise rendue, et les styles **calculés** au focus (`border`, `outline`, `box-shadow`).
- **Nom accessible** : panneau **Accessibilité** de DevTools, lire le nom calculé et sa source ; à défaut donner `aria-label`, `aria-labelledby`, le texte du nœud et `title`.
- **Suite de tabulation** : dans la console de l'iframe, un écouteur la donne sans rien noter à la main — `document.addEventListener('focusin', e => console.log(e.target.id || e.target.tagName, e.target.getAttribute('tabindex')), true)`.
- **Ce qu'on reproduit** : à l'identique, ce qu'une formule peut lire (valeurs converties, messages d'erreur, défauts des propriétés) ; l'interface (textes affichés, noms accessibles) suit le relevé mais se corrige librement : textes laissés en anglais traduits, coquilles et bizarreries écartées. Deux locales seulement, fr-FR et en-US ([support de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md)) : un relevé de langue se fait dans ces deux-là, sans démêler les réglages de Power Apps (compte, navigateur, balise exacte).
- **Une réponse = une mesure** : extrait DOM copié plutôt que décrit, suite de tabulation relevée, capture quand le visuel compte, date et terrain. Pas d'extrapolation d'un contrôle à l'autre, et la doc Microsoft ne vaut pas preuve. Les verdicts d'un relevé se consignent dans la doc du comportement ([support](support.md)), pas dans une fiche à part.

## Fluent UI

- [microsoft/fluentui](https://github.com/microsoft/fluentui) (branche `master`) : `packages/react-components/theme-designer/src` et `packages/tokens/src`, le calcul du thème que Power Apps applique à ses thèmes modernes — relevé, expliqué et confronté au player dans [calcul du thème Fluent](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/fluent-theme-calcul.md), porté par `Typing/BrandPalette.cs` de la lib.

## Power Fx dans le navigateur

- [NETWORG/power-fx-wasm-demo](https://github.com/NETWORG/power-fx-wasm-demo) et [billet de J. Hajek](https://hajekj.net/2022/10/17/power-fx-in-javascript/) (2022) : Blazor WASM (.NET 7, Power Fx 0.2.3-preview), front React, appels `[JSInvokable]` (évaluation, serveur de langage) en JSON. Preuve de faisabilité, sans AOT ni mesures.
- [ECas95/canvas-app-visualizer](https://github.com/ECas95/canvas-app-visualizer) : analyseur statique de canvas apps (TypeScript) ; hôte Blazor WASM avec Power Fx 1.8.1 et frontière `JSExport` en JSON ([PR #12](https://github.com/ECas95/canvas-app-visualizer/pull/12)), parser chargé à la demande dans l'app React ([PR #13](https://github.com/ECas95/canvas-app-visualizer/pull/13)). Analyse seulement, pas d'exécution.
- [ECas95/powerfx-playground](https://github.com/ECas95/powerfx-playground) : évaluateur local partiel, service .NET optionnel avec l'interpréteur 1.8.1.

## pp-toolkit

- `docs/fr/tests.md` : les limites des tests côté Microsoft — pas d'exécution locale, Test Engine déprécié depuis avril 2026 —, que ce runtime lève.
- `reference/controls/README.md` et `scripts/controls-*.mjs` : la génération du catalogue des contrôles ([reference](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/reference.md)) — [gdelaunay/pp-toolkit](https://forgejo.gdelaunay.fr/gdelaunay/pp-toolkit.git), commit `8534f58`.

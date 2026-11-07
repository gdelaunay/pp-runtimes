# Frontend d'HyperpowerApps

> Note de conception, et plan des tranches qui restent. La tranche 1 est codée : [`react/`](react/) (React + Fluent v9, six contrôles). Elle prolonge la [roadmap](../ROADMAP.md) (étape 4) et suppose ses acquis, faits : le runtime de dev qui sert l'état de l'app par WebSocket ([protocole](protocol.md)), la réactivité qui ne publie que ce qui change ([réactivité](../docs/engine/runtime.md#réactivité)), les fonctions canvas à effets. Ce qui suit vise d'abord les contrôles modernes (Fluent) ; les classiques suivent, voir *Limites*.

## Démarrer

| Besoin | Où |
|---|---|
| Lancer le front (dev) | `cd frontend/react && npm install && npm run dev` → `http://localhost:5173` ; se branche sur `ws://localhost:5180/ws`, `VITE_WS_URL` pour un autre port |
| Lancer le runtime de dev | `dotnet run --project engine/src -- dev <dossier de l'app>` (SDK .NET 10), WebSocket sur `ws://localhost:5180/ws` ([hosting](../docs/engine/hosting.md)) |
| Une app pour essayer | `engine/tests/fixtures/apps/Runtime` : saisie, galeries (imbriquées), formulaire, composant, timers, plusieurs écrans |
| Messages échangés | [protocol.md](protocol.md) : champs, clés, valeurs JSON, ce que l'UI doit faire |
| Propriétés de chaque contrôle | [reference/controls.json](../reference/controls.json) : types, défauts, enums ([format](../docs/engine/reference.md#format)) |
| Comportements relevés dans Studio | [fiche galeries](../docs/fiche-galeries.md), [fiche saisie](../docs/fiche-saisie.md) |
| Ce que le moteur reproduit | [support](../docs/support.md) |

## Le point qui rend le frontend bon marché (et les limites)

Deux faits, vérifiés en lisant l'écosystème Fluent, pas en le réinventant :

1. **Power Apps a construit ses contrôles modernes sur Fluent.** Même design system, mêmes jetons. Le « catalogue de contrôles → composants » des contrôles modernes est donc un **mapping quasi 1:1** vers des composants existants, pas une écriture de rendu. `Button`, `TextInput`, `Dropdown`, `ComboBox`, `Checkbox`, `Toggle`, `Slider`, `SpinButton`, `Rating`, `Label`, etc. existent déjà ; `Gallery`, `Form`, `Table` se **montent** à partir des primitives Fluent (`FluentList`, `FluentTable`, `FluentForm`) au lieu de s'inventer. Coût réel : du câblage (props Power Apps ↔ props Fluent), des **semaines**, pas des mois de création.
2. **`@fluentui/web-components` sont agnostiques du framework.** Les mêmes `<fluent-*>` personnalisables se rendent identiques pilotés depuis React et depuis du JS vanilla. Donc le renderer n'est pas écrit deux fois pour les deux plans ci-dessous : **Fluent WC est la couche commune**. C'est ce qui rend la bascule React → htmx bon marché au lieu de coûteux, et c'est le contraire du « tu devras tout réécrire » qu'on pourrait craindre.

**Le frontend est le morceau le moins risqué du projet.** La difficulté reste la pile d'exécution (réactivité, fonctions à effets, délégation : voir la [roadmap](../ROADMAP.md)). Le « joli » est presque gratuit — d'où la stratégie : valider le dur d'abord (le test runner sans rendu, fait), et le frontend quand le modèle d'état est prouvé.

**Limites à poser franchement :**
- *Périmètre* : les composants PCF custom ne se rendront pas fidèlement. C'est une frontière de scope, pas un bug.
- *Contrôles classiques, plus tard* : dans le player, ils sont écrits en [WinJS](https://github.com/winjs/winjs) (MIT, archivé), propriétés réactives (`getValue`/`setValue`, un `onChangeX` par propriété ; voir [références](../docs/references.md#player-power-apps-observé)). WinJS sert de référence de comportement, pas de dépendance : réimplémenter le petit sous-ensemble utilisé (liste dans [Rendu](#rendu)), propriétés tirées du catalogue de `reference/`.
- *Ce qui n'est PAS offert* : la **sémantique runtime** — focus, sélection de ligne de galerie, état d'un contrôle après `Reset`, navigation d'écran, délégation sur les vraies données. Ces comportements ne viennent pas de Fluent, ils viennent du moteur et de l'orchestration. Le rendu cache la difficulté, il ne la supprime pas.

## Le protocole, commun aux deux plans

Le contrat ne change pas selon le front : un WebSocket dans les deux sens (événements ordonnés, pas de requête HTTP par frappe). Le moteur envoie **un lot par action**, le front l'applique en une frame et renvoie des événements. Référence complète : [protocol.md](protocol.md) ; en bref :

```
runtime  --{ack, screen?, rows?, selected?, props?}-->  UI   (un message par événement traité)
UI       --{seq, input | change | select | viewport}--> runtime
```

**Le point clé** : `Select`/`SetProperty` des tests ([docs/tests.md](../docs/tests.md)) prennent le même chemin dans le moteur que les événements montants. Le front n'est pas requis pour que le protocole serve aux tests.

## Rendu

À écrire au fil de l'étape 4, contrôle par contrôle. Ce qui est déjà acquis :

- **Arbre** : `screen.elements` (type, parent, ordre) ; un contrôle de type `null` est inconnu du catalogue, à ignorer ou à rendre comme une boîte vide.
- **Propriétés** : toutes celles du catalogue qui se rendent arrivent dans `props`, défauts du catalogue compris ; le front n'évalue rien. `X`, `Y`, `Width`, `Height` : position et taille dans le parent ; `Visible` ; `DisplayMode` (`Edit`, `View`, `Disabled`) ; couleurs en `#rrggbbaa`.
- **Galeries** : le modèle (enfants de la galerie) est répété pour chaque identité de `rows` ; valeurs par ligne sous `contrôle.Propriété#ligne` ; ligne sélectionnée : `selected`.
- **Conteneurs à disposition automatique** : propriétés `autoLayoutInputs` et `gridLayoutInputs` du catalogue pour leurs enfants.
- **Composants** : contrôles de `screen.components`, valeurs préfixées par l'instance.
- **Layout de l'app** : le viewport de l'app est une sous-fenêtre redimensionnable de la page, pas la fenêtre du navigateur (voir [Étapes](#étapes-du-front)). Fixe (`DocumentLayoutScaleToFit`, défaut) → le canvas de conception (`DocumentLayoutWidth/Height` du `.msapr`) est mis à l'échelle dans la fenêtre (`transform: scale`, letterbox si `MaintainAspectRatio`) ; Réactif → pas d'échelle, `Screen.Width/Height` suivent la taille de la fenêtre (nouveau message remontant à définir — `viewport` sert déjà au défilement des galeries), `Screen.Size` (1–4) via `App.SizeBreakpoints`. Le mode et les dimensions de conception doivent arriver dans le message `screen` ; côté moteur c'est un manque ([ROADMAP, À combler](../ROADMAP.md#à-combler)) : les clés sont relevées dans pp-toolkit `reference/app-settings.md`.
- **Correspondance contrôle → rendu** : le registre vit dans [`react/src/render.tsx`](react/src/render.tsx), un objet `type du catalogue → composant`. Ce qu'il couvre à la tranche 1 :

| Type publié | Rendu |
|---|---|
| `Screen` | conteneur, fond `Fill` (à `null` : blanc) |
| `Label`, `Classic/Button`, `Classic/TextInput`, `Classic/Icon`, `Rectangle` | HTML nu stylé par les propriétés publiées |
| `CanvasComponent` | instance : un conteneur à ses `X/Y/Width/Height`, les contrôles de la définition avec le préfixe de l'instance |
| autre (galerie, formulaire, timer, type inconnu) | emprise annotée `nom · type`, pour que ce qui manque soit visible |

  Les classiques n'ont pas besoin de Fluent : `Fill`, `Color`, `Size`, `Font`, `Border*`, `Radius*`, `Padding*` arrivent résolus du moteur, défauts du catalogue compris — le front n'a donc ni catalogue ni logique de défaut, et ne fait qu'appliquer des styles. Fluent intervient pour les contrôles modernes (étape 5), le thème et les icônes ([`react/src/icons.ts`](react/src/icons.ts), table partielle : les 180 valeurs de `Classic/Icon` restent à cartographier, étape 6).
- **Classiques, cœur du catalogue** (`family: Classic` de `reference/controls.json`, 60 au total) — **liste indicative, rien n'est tranché** : à ajuster d'après les contrôles réellement présents dans les apps visées, au fil de l'implémentation. Première ébauche, à rendre : Label, Classic/Button, Classic/TextInput, Classic/DropDown, Classic/CheckBox, Classic/Radio, Classic/Toggle, Classic/Slider, Classic/DatePicker, Classic/ComboBox, Classic/Icon, Image, Rectangle, Circle, HtmlViewer, Gallery, Form/FormViewer (+ DataCard/TypedDataCard, FluidGrid), DataTable(+Column), ListBox, Lookup, GroupContainer, Attachments. Écartés pour l'instant (longue traîne, à reconsidérer si une app cible les utilise) : caméra, code-barres, micro, audio/vidéo, PowerBI, PDFViewer, FormsPro, Export/Import, charts, formes exotiques (Star, Octagon…), PenInput, RichTextEditor, SpeechControl, SalesNavigator, MixedReality, EntityForm. Fidélité visuelle : comme le reste, relevée contre le player (fiche par contrôle, méthode de [références](../docs/references.md#player-power-apps-observé)) ; WinJS ([cloné dans `_upstream`](../../README.md)) reste une référence de comportement, pas de look ni de dépendance.

## Plan v1 — React + Fluent UI v9

Objectif : **vitesse de développement**, pas élégance. Écosystème riche, raccourcis clavier/focus/accessibilité gérés, on valide vite l'adhésion.

- **Composants** : `@fluentui/react-components` v9 (`FluentProvider` + thème Fluent = jetons Power Apps modernes). Mapping `NomDuContrôle → FluentComponent` dans un registre, un `<ControlRenderer>` qui lit les props courantes et rend le Fluent correspondant.
- **État** : un petit **store externe** (`Map<name, value>`) tenu à jour par les paquets WS, consommé via `useSyncExternalStore`. Pas de Redux, pas de framework d'état — le runtime *est* le state, le store n'est qu'un miroir. Une valeur arrive, le composant abonné se re-render, c'est tout.
- **Remontée** : `onClick` → `{seq, select: "Button1"}` sur le WebSocket. Pas d'optimistic UI : le front attend le paquet descendant, cohérent avec un modèle « le moteur est roi ».

Idéal pour le MVP : on démontre `pp apps preview` et une démo parlante en quelques jours de câblage, le temps de prouver que des gens veulent du Power Apps local.

## Plan v2 — htmx + Fluent WC + _hyperscript (low-tech)

Objectif : **disparaître**. Le moteur est le state ; le front ne devrait pas être une app qui synchronise un state, juste une **projection** du state serveur. C'est le modèle htmx. Et sur ce cas précis, htmx est conceptuellement plus juste que React — pas pour la pureté, pour l'adéquation au problème : « le serveur recalcule, le client affiche ».

**Mais htmx ne sert pas ici dans son mode par défaut.** Point important : htmx, tel qu'on le vend, *swap du HTML*. Ce qu'on veut, c'est des **données** (les `props` du lot) appliquées à des composants `<fluent-*>` **déjà en place**. Trois réponses, à combiner :

1. **Abonner htmx au WebSocket, intercepter avant le swap.** L'[extension WebSocket](https://htmx.org/extensions/ws/) d'htmx 2 (`hx-ext="ws"`, `ws-connect="/ws"` ; l'attribut `hx-ws` d'htmx 1 n'existe plus) déclenche `htmx:wsBeforeMessage` avec le message brut dans `event.detail.message`. On annule cet événement : aucun swap, htmx devient le transport, pas le renderer. (`htmx:wsAfterMessage` arrive après le swap et ne s'annule pas.)
2. **`_hyperscript` pour appliquer l'état sans écrire du framework.** La question que j'oubliais, et qui change le plan : c'est quoi une « couche qui applique » sans React ? **_hyperscript** — le DSL de Carson Gross (auteur d'htmx), quelques lignes par élément, orienté événements et effets DOM directs. `on … set …` applique une valeur à un attribut/propriété/`@text` sans composant, sans état, sans build.
3. **Remonter les événements au format du protocole.** `ws-send` envoie les valeurs du formulaire en JSON avec un champ `HEADERS`, pas nos messages : `htmx:wsConfigSend` permet d'en remplacer le corps (`event.detail.messageBody`) par `{seq, select: …}`.

```html
<!-- la balise racine écoute le flux d'état, sans swap -->
<body hx-ext="ws" ws-connect="/ws"
      _="on htmx:wsBeforeMessage(event)
           halt the event
           set m to JSON.parse(event.detail.message)
           for key in Object.keys(m.props or {})
             …appliquer m.props[key] à l'élément et à la propriété de la clé (élément.Propriété[#ligne…])
           end
         end">
  <fluent-label id="Label1">…</fluent-label>

  <!-- le clic repart par le WS ; htmx:wsConfigSend remplace le corps par {seq, select: "Button1"} -->
  <fluent-button id="Button1" ws-send>…</fluent-button>
</body>
```

Le `#id` **est** le nom de contrôle Power Apps : `Label1`, `Button1` deviennent les sélecteurs DOM (dans une galerie, l'id porte la ligne, `lblNom#@3` : `#` et `=` s'échappent dans un sélecteur, `CSS.escape`). Pas de mapping composant, la structure HTML *est* la projection de l'arbre de l'écran (`screen.elements` du protocole), et l'état arrive par les `props`. C'est plus court que le plan React, et ça n'a pas de cycle de build ni de bundle.

**_hyperscript en détail** (ce que le plan retire vraiment, et ce qu'il rend) :
- *Ce qu'il est* : un langage d'événement minimaliste, ~une dizaine de mots (`on`/`when`/`set`/`tell`/`post`/`trigger`/`halt`), exécuté à la volée dans l'attribut `_`.
- *Pourquoi il tient* : notre seul besoin est `événement → effet DOM`. Pas de logique de composition, pas de state propre. `set` et `tell` suffisent.
- *Ce qu'il ne remplace pas* : la logique conditionnelle complexe, l'état local de composants, la récursivité de rendu. Mais ça n'existe pas dans notre contrat — le moteur tient tout ça.
- *Le risque* : la lisibilité retombe vite, et _hyperscript est un pari plus rare que React ; moins de doc, moins de gens qui connaissent. Acceptable pour une v2, assumé comme *optionnel* : le protocole étant le même, on peut livrer v1 et garder v2 comme un simple autre client.

**Décision réaliste** : **v1 React d'abord** (vitesse, écosystème, on prouve la valeur), **v2 htmx+Fluent WC ensuite** si le produit prend — pas comme réécriture du renderer (les Web Components sont les mêmes), mais comme **second consommateur du protocole**. Et comme les deux partagent Fluent WC, v2 est « une page HTML avec des `<fluent-*>` + un écouteur WS », pas un nouveau frontend.

## Ce qui est vrai dans les deux plans

Le protocole reste identique, donc seul le rendu change :

| | v1 React/Fluent | v2 htmx + _hyperscript |
|---|---|---|
| composants | `@fluentui/react-components` v9 | `<fluent-*>` Web Components |
| état | store externe + `useSyncExternalStore` | le DOM lui-même, `set`/`tell` |
| remontée | `onClick` → WS | `ws-send` + `htmx:wsConfigSend` |
| bundle | build, node_modules, thème | une page, quelques attributs |
| effort initial | faible (écosystème) | faible mais moins balisé |
| parité rendu | — | **mêmes composants** via les WC |

## Étapes du front

Ordre logique, cohérent avec la [roadmap](../ROADMAP.md) (étape 4). Les deux premiers points sont faits : le runner de tests headless a validé le dur sans front, et le protocole est figé, servi par le runtime de dev ([protocol.md](protocol.md)). La suite, dans l'ordre — chaque tranche est démontrable sur la fixture `engine/tests/fixtures/apps/Runtime` :

1. **Squelette + tranche verticale minimale** (plan v1) : projet React + `@fluentui/react-components`, client WS, store miroir + `useSyncExternalStore`, registre et `<ControlRenderer>` ; position absolue, textes, couleurs ; un clic aller-retour (`select` → lot → re-render). Contrôles suffisants : Screen, Rectangle, Label, Classic/Button, Classic/TextInput, Icon. Fait ([`react/`](react/)) : `store.ts` (un lot = une frame, nouvel écran chasse les valeurs précédente), `client.ts` (seq/ack, reconnexion), `render.tsx` (registre, position absolue, `Visible`, emprises), `controls.tsx` (six contrôles, saisie avec valeur locale tant que ses événements sont en vol). Testées : rendu par projection statique sur un lot écrit à la main ([`render.test.tsx`](react/src/render.test.tsx)), et bout-en-bout réel contre `pp-canvas dev` de la fixture `Runtime` (`PP_DEV_WS=… npx vitest run src/live.test.tsx`). La fixture a gagné sa géométrie (`X`, `Y`, `Width`, `Height`), sans quoi tout s'empilait en (0,0).
2. **Layout de l'app** : dépend du comblement côté moteur ([ROADMAP, À combler](../ROADMAP.md#à-combler), « Layout de l'app ») : mode et dimensions de conception dans le message `screen`, conteneur à l'échelle en Fixe, message de taille de fenêtre en Réactif. Le viewport de l'app est une **sous-fenêtre de la page**, redimensionnable à la souris ou en px (presets de tailles comme les appareils du preview de Studio) — pas la fenêtre du navigateur : en Fixe elle borne le scale, en Réactif sa taille est envoyée au moteur. Le chrome (poignées, inputs, presets) est du pur front, sans effet sur le protocole. À faire tôt pour ne pas coder le positionnement deux fois. Constaté en codant la tranche 1 : `App.Width`, `App.Height`, `App.Size`, `App.DesignWidth/DesignHeight` et `Screen.Width`, `Screen.Height`, `Screen.Fill` arrivent à `null`, et `App.Theme` n'est pas publié du tout (c'est un record) — le front se rabat donc sur 640 × 1136 et un fond blanc.
3. **Interaction complète** : saisie (`TriggerOutput`/`DelayOutput`, frappes fusionnées, focus préservé quand les props changent), sélection de ligne de galerie, `viewport`/pagination au défilement, navigation multi-écrans, état `busy`.
4. **Layouts composés** : GroupContainer (auto-layout horizontal/vertical/stack/grid), Gallery (template répété, hauteur variable), Form/DataCard (colonnes, FluidGrid), DataTable. Le morceau jugé le plus difficile — prévoir des relevés dans Studio au fur et à mesure.
5. **Contrôles modernes** : mapping quasi 1:1 vers Fluent v9, registre à compléter ; thème (valeurs du thème choisi, [À combler](../ROADMAP.md#à-combler)).
6. **Look des classiques** : fiche de relevé par contrôle contre le player, CSS brut au plus près des mesures ; le sous-ensemble rendu suit la [liste indicative](#rendu), qui variera selon les apps cibles.
7. **Intégration** : le front servi par le runtime de dev (une commande `preview`), puis seulement, si la valeur est prouvée, la v2 htmx comme second consommateur du protocole (pas une réécriture : mêmes Fluent WC).

## Ouverture / à vérifier avant d'en faire un argument

- *Licence & droits* : Fluent UI et Web Components sont **MIT** — les *utiliser* est un droit. Les contrôles Power Apps *eux-mêmes* (rendu propriétaire, connecteurs, service) ne sont pas dans le périmètre.
- *Fluent WC et la parité « moderne »* : les WC couvrent-ils tous les contrôles modernes que Power Apps expose, ou React v9 en a-t-il en plus ? À lister avant de promettre une app complète en v2.
- *`useSyncExternalStore`* : la voie la plus propre pour le plan React, mais à confirmer avec le thème Fluent (`FluentProvider`) en contexte de mises à jour externes.
- *hype* : ne pas vendre « on clone Power Apps ». Vendre « un runtime Power Fx qui tourne où on veut, avec un front de ton choix ». Le frontend n'est pas l'argument — le moteur l'est.

Code de référence : `../engine/src/` (le moteur ; `Hosting/` : le runtime de dev), [ROADMAP.md](../ROADMAP.md) (le plan), [docs/tests.md](../docs/tests.md) (le contrat de tests, même chemin que les événements).

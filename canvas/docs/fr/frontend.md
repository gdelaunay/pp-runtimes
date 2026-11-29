# Frontend

Projette l'état d'une app servie par le runtime de dev, et renvoie les événements de l'utilisateur. Vite + React 19 + TypeScript, `frontend/react/` ; les chemins ci-dessous en partent. Ce qui est rendu : [support](support.md#contrôles-rendus). [Retour](README.md)

Deux voies, une origine pour le front : `dist/` est produit par `npm run build`, puis embarqué dans le moteur s'il existe au build ([hosting](hosting.md#front-servi)) et servi par `pp-canvas-runtime dev` ; en développement, `npm run dev` (Vite) tient la page à chaud — `node dev.mjs` (racine de `canvas/`) lance moteur et Vite ensemble. Origine unique et routes proxées vers le moteur : [protocole](protocol.md#une-origine).

Dépendances : `react`, `react-dom`, `@fluentui/react-components` v9 (`FluentProvider`), `@fluentui/react-datepicker-compat` (champ date), `@fluentui/react-icons` (importé par famille, `@fluentui/react-icons/svg/mic` : l'entrée principale tire toutes les icônes, 18 Mo que Vite charge en entier en dev ; le lint l'interdit), `dompurify` (nettoyage du `HtmlText` de `HtmlViewer`) ; tests : `vitest`, `jsdom`.

## Flux

```
WebSocket /ws/<id> ─▶ Client.onmessage ─▶ Store.apply(lot)
                                     │ statut (écran, layout, ack…) ; valeurs ; numéro de lot par cible
                                     ▼
              useStatus / useTarget ──▶ App ─ AppFrame ─ CurrentScreen ─ ControlNode ─▶ REGISTRY[type] ─▶ vue
vue (clic, frappe), AppFrame (taille) ──▶ Client.select / input / change / resize ──▶ WebSocket
```

L'app à brancher se choisit avant, par HTTP ([hôte](frontend/state.md#hôte-choisir-une-app)) : sans app, la vue app s'affiche vide ; « Changer d'app » pose le panneau d'exploration des dossiers sur la scène, sans la quitter. Une app ouverte, son panneau flotte en haut à gauche : replié, un bouton icône ; déplié (le bouton reste en place), l'arbre de ses écrans, un par racine — un clic ouvre l'écran (`navigate`), le courant est en gras.

## Modules

| Module | Fichiers | Doc |
|---|---|---|
| Hôte (choisir une app, ses écrans) | `api.ts`, `host.tsx`, `explorer.tsx`, `screens.tsx` | [state](frontend/state.md#hôte-choisir-une-app) |
| État et transport | `protocol.ts`, `keys.ts`, `store.ts`, `runtime.tsx`, `client.ts` | [state](frontend/state.md) |
| Rendu des contrôles | `render.tsx`, `views/view.ts`, `views/classic/`, `views/modern.tsx`, `views/fluent-v9.tsx`, `style.ts`, `a11y.ts`, `icons.ts`, `classic-icons.ts`, `input.ts`, `field.ts` | [rendering](frontend/rendering.md) |
| Sous-fenêtre de l'app | `frame.tsx`, `scale.ts`, `App.tsx`, `confirm.tsx`, `errorbar.tsx`, `theme.ts`, `index.css` | [layout](frontend/layout.md) |
| Langue du chrome | `i18n.ts`, `en.json` | [conventions](#conventions) |
| Tests | `*.test.ts(x)`, `testdata.ts`, `test-setup.ts` | [testing](frontend/testing.md) |

Entrée : `main.tsx` monte `Host`, qui choisit l'app (celle de `?app=<id>`, la seule ouverte, sinon vue app vide), puis crée un `Store` et un `Client` branchés sur `/ws/<id>` et monte `App` sous `RuntimeProvider` ; `App` porte le `FluentProvider` (thème du chrome). `VITE_WS_URL` surcharge explicitement la base du WebSocket.

## Dépendances entre modules

- `protocol.ts`, `keys.ts`, `scale.ts`, `style.ts`, `api.ts` : aucune dépendance (sauf types de `protocol.ts`).
- `store.ts` : `protocol`, `keys`. `client.ts` : `protocol`, `store`.
- `explorer.tsx` : `api`. `host.tsx` : `api`, `store`, `client`, `explorer`, `App`.
- `screens.tsx` : `runtime`.
- `runtime.tsx` : `store`, `client` ; seul accès des composants au store et au client.
- `render.tsx`, `frame.tsx` : `runtime`, `keys`, `style` ou `scale`. Les vues (`views/*`) : `views/view.ts` pour leur contrat, `runtime`, `style`, `a11y`, `icons`, `input`, `field`. `field.ts` : `runtime`, `input`. Une vue n'importe jamais une autre vue : `render.tsx` est le seul endroit qui connaît les trois familles.

## Conventions

- Le front ne réévalue rien et n'anticipe rien : l'état vient du moteur seul (contrat : [protocole](protocol.md#ce-que-lui-doit-faire)). Seule exception, la valeur locale d'un champ pendant la frappe ([field](frontend/rendering.md#vues)). Le choix de l'app est hors de là : c'est l'hôte qui le traite (`api.ts`), pas le protocole.
- Rien n'est singleton : store et client viennent du `RuntimeProvider`.
- Un composant lit l'état par `useStatus(sélecteur)` (statut global) ou `useTarget(cible)` (valeurs d'un contrôle), jamais en s'abonnant à tout ; `useTarget` ne donne accès qu'à sa cible ([state](frontend/state.md#hooks-et-règles-de-lecture)).
- Propriétés lues par un `Read` et converties par `num`, `bool`, `word`, `cssColor` : une valeur d'un autre type vaut `undefined`.
- Noms Power Apps conservés tels quels (types, propriétés, enums) ; commentaires en français.
- Textes du chrome en français ou en anglais selon la langue du navigateur (`i18n.ts`) : ``tr`…` ``, dont la clé est le texte français, l'anglais venant de `en.json` ; le moteur suit la même langue, ses messages arrivent traduits. Les textes que les contrôles affichent (« Aucun élément à afficher », noms accessibles…) passent aussi par ``tr`…` `` ([support](support.md)). Tests : français imposé (`test-setup.ts`).
- Le chrome (bandeau, sous-fenêtre) est en composants Fluent v9 avec les tokens du thème, sans style propre hors mise en page (`index.css`) ; l'app rendue garde les styles calculés par le moteur, dans son propre `FluentProvider` monté depuis le champ `theme`.
- Bibliothèque lourde d'un seul contrôle (PDF.js, Babylon.js, lecteur de codes-barres) : importée par `import()` dans sa vue, au premier usage, jamais en tête de fichier ; le build la sort du bundle principal, dans un fichier à son nom (`vite.config.ts` : `LAZY`, Babylon dans `assets/babylon/`). Le chargement de la page n'en paie rien.

## Où toucher pour…

| Besoin | Endroit |
|---|---|
| Nouveau contrôle | une vue dans le fichier de sa famille (`views/classic/`, `views/modern.tsx`, `views/fluent-v9.tsx`), entrée dans `REGISTRY` (`render.tsx`) |
| Style commun à des contrôles | `style.ts` |
| Nouvelle saisie (champ) | `field.ts` (`useField`), rythme dans `input.ts` |
| Focus, nom accessible, langue, anneau | `a11y.ts` (valeurs publiées → attributs) et `index.css` (`classicFocus`) |
| `DisplayMode` d'un moderne (`disabled`, `aria-disabled`, `readOnly`, gestes refusés) | `interaction` (`a11y.ts`) |
| Icône classique | `classic-icons.json` (`classic-icons.ts`) ; `ModernIcon` : `CLASSIC_ICONS` (`icons.ts`) |
| Nouveau message du protocole | `protocol.ts` (types), `client.ts` (envoi) ou `store.ts` (réception), [protocole](protocol.md) |
| Nouvel appel à l'hôte (ouvrir, explorer) | `api.ts` (route et types), `explorer.tsx` (l'UI qui s'en sert), [hosting](hosting.md#http-de-lhôte) |
| Champ d'état global | `Status` (`store.ts`), lu par `useStatus` |
| Sous-fenêtre, ratio d'affichage, presets, échelle | `frame.tsx`, `scale.ts` |
| Thème du chrome (clair/sombre/auto) | `useTheme` (`theme.ts`) |
| Thème de l'app (rampe publiée par le moteur) | `appTheme`, `useAppTheme` (`theme.ts`), `theme` dans `App.tsx` |
| Texte du chrome | ``tr`…` `` (`i18n.ts`), puis `node scripts/i18n-test.mjs --write` et l'anglais dans `en.json` |

## Tenir la doc à jour

Règles communes — format d'une page, maison d'un fait, contenu : [docs](README.md#règles).

- Un fichier par module dans `docs/fr/frontend/`, et sa traduction dans `docs/en/frontend/`.
- Contrôle ou propriété rendu : [support](support.md#contrôles-rendus). Point d'entrée qui change : « Où toucher pour… ».

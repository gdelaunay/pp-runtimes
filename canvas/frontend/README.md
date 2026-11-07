# Frontend d'HyperpowerApps

Rendu d'une canvas app servie par le runtime de dev ([protocole](protocol.md)). Étape 4 de la [roadmap](../ROADMAP.md). Codé : [`react/`](react/) (plan v1, six contrôles). Le reste de ce document est le plan.

## Démarrer

| Besoin | Où |
|---|---|
| Lancer le runtime de dev | `dotnet run --project engine/src -- dev <dossier de l'app>` (SDK .NET 10), WebSocket sur `ws://localhost:5180/ws` ([hosting](../docs/engine/hosting.md)) |
| Lancer le front | `cd frontend/react && npm install && npm run dev` → `http://localhost:5173` ; `VITE_WS_URL` pour un autre runtime |
| Tests du front | `npm test` ; bout-en-bout contre un runtime de dev lancé sur la fixture `Runtime` : `PP_DEV_WS=ws://localhost:5180/ws npm run test:live` |
| Une app pour essayer | `engine/tests/fixtures/apps/Runtime` : saisie, galeries (imbriquées), formulaire, composants, timers, plusieurs écrans |
| Messages échangés | [protocol.md](protocol.md) : champs, clés, valeurs JSON, ce que l'UI doit faire |
| Propriétés de chaque contrôle | [reference/controls.json](../reference/controls.json) : types, défauts, enums ([format](../docs/engine/reference.md#format)) |
| Comportements relevés dans Studio | [fiche galeries](../docs/fiche-galeries.md), [fiche saisie](../docs/fiche-saisie.md) |
| Ce que le moteur reproduit | [support](../docs/support.md) |

## Principes

- **Le moteur tient l'état, le front le projette.** Toutes les propriétés qui se rendent arrivent résolues (défauts du catalogue compris) : le front n'évalue rien, n'a pas de catalogue, et n'affiche rien d'anticipé.
- **Contrôles modernes : mapping quasi 1:1 vers Fluent v9.** Power Apps les a construits sur Fluent (mêmes jetons) ; `Gallery`, `Form`, `Table` se montent à partir des primitives Fluent.
- **Contrôles classiques : CSS brut.** Dans le player, ils sont écrits en [WinJS](https://github.com/winjs/winjs) (MIT, archivé ; voir [références](../docs/references.md#player-power-apps-observé)). WinJS sert de référence de comportement, pas de look ni de dépendance ; le look est relevé contre le player.
- **Hors périmètre** : les composants PCF custom.
- **Ce que Fluent n'apporte pas** : la sémantique runtime (focus, sélection de ligne, état après `Reset`, navigation, délégation) vient du moteur et du protocole.

## Rendu

- **Arbre** : `screen.elements` (type, parent, ordre) ; un contrôle de type `null` est inconnu du catalogue.
- **Propriétés** : `X`, `Y`, `Width`, `Height` : position et taille dans le parent ; `Visible` ; `DisplayMode` (`Edit`, `View`, `Disabled`) ; couleurs en `#rrggbbaa`.
- **Galeries** : le modèle (enfants de la galerie) est répété pour chaque identité de `rows` ; valeurs par ligne sous `contrôle.Propriété#ligne` ; ligne sélectionnée : `selected`.
- **Conteneurs à disposition automatique** : propriétés `autoLayoutInputs` et `gridLayoutInputs` du catalogue pour leurs enfants.
- **Composants** : contrôles de `screen.components`, valeurs préfixées par l'instance.
- **Layout de l'app** : fait ([`frame.tsx`](react/src/frame.tsx), [`scale.ts`](react/src/scale.ts)). La sous-fenêtre de l'app est redimensionnable (poignées natives, px, presets d'appareils), pas la fenêtre du navigateur. Fixe : le canvas de conception est mis à l'échelle (`scale`, letterbox si `maintainAspectRatio`, étiré sinon). Réactif : pas d'échelle, la taille de la sous-fenêtre est envoyée en `resize` (différée de 150 ms pendant un glisser). Le moteur tient `App.Width/Height` (dimensions de conception en Fixe, taille rapportée en Réactif) et `Screen.Width/Height` avec. Reste : `App.Size`, `Screen.Size` et `Screen.Orientation` (seuils à relever dans Studio), et la zone `ShowStatusBar`.

### Registre

[`react/src/render.tsx`](react/src/render.tsx) : `type du catalogue → composant`.

| Type publié | Rendu |
|---|---|
| `Screen` | conteneur, fond `Fill` (à `null` : blanc) |
| `Label`, `Classic/Button`, `Classic/TextInput`, `Classic/Icon`, `Rectangle` | HTML stylé par les propriétés publiées ; icônes : [`icons.ts`](react/src/icons.ts), table partielle vers Fluent |
| `CanvasComponent` | conteneur à ses `X/Y/Width/Height`, contrôles de la définition préfixés par l'instance |
| autre | emprise annotée `nom · type` |

### Classiques à rendre

Liste indicative (`family: Classic` de `reference/controls.json`, 60 au total), à ajuster selon les apps visées :

- **À rendre** : Label, Classic/Button, Classic/TextInput, Classic/DropDown, Classic/CheckBox, Classic/Radio, Classic/Toggle, Classic/Slider, Classic/DatePicker, Classic/ComboBox, Classic/Icon, Image, Rectangle, Circle, Arrow, HtmlViewer, Timer, Rating, Gallery, Form/FormViewer (+ DataCard/TypedDataCard, FluidGrid), DataTable (+ DataTableColumn), DataGrid, ListBox, Lookup, GroupContainer, Attachments, AddMedia.
- **Écartés pour l'instant** : Camera, Barcode, BarcodeScanner, Microphone, Audio, Video, Classic/StreamVideo, PowerBI, PDFViewer, FormsPro, Export, Import, charts (BarChart, LineChart, PieChart, Legend), formes (Triangle, Pentagon, Hexagon, Octagon, Star, PartialCircle), PenInput, RichTextEditor, SpeechControl, SalesNavigatorAccount, SalesNavigatorLead, EntityForm.

## Plan v1 — React + Fluent UI v9

Objectif : vitesse de développement. Codé dans [`react/`](react/) :

- `store.ts` : miroir de l'état, un lot appliqué en une fois ; chaque cible (contrôle, galerie) porte le numéro du dernier lot qui l'a touchée, et seul un contrôle touché se re-rend (`useSyncExternalStore`).
- `client.ts` : WebSocket, `seq`/`ack`, reconnexion.
- `render.tsx`, `controls.tsx`, `style.ts` : registre, position absolue, contrôles.
- Saisie : valeur locale tant que ses événements sont en vol (règle du champ qui a le focus).

## Plan v2 — htmx + Fluent WC + _hyperscript

Second consommateur du même protocole, si le low-tech a du sens une fois la valeur prouvée. Le front n'y est qu'une projection : une page HTML avec des `<fluent-*>` (Web Components Fluent, agnostiques du framework, même rendu que v1) et un écouteur WebSocket.

1. **htmx comme transport, pas comme renderer.** L'[extension WebSocket](https://htmx.org/extensions/ws/) d'htmx 2 (`hx-ext="ws"`, `ws-connect="/ws"`) déclenche `htmx:wsBeforeMessage` avec le message dans `event.detail.message` ; on l'annule : aucun swap.
2. **_hyperscript applique l'état** : `on … set …` écrit une valeur dans un attribut, une propriété ou `@text`, sans composant ni build.
3. **Remontée** : `ws-send` envoie les valeurs du formulaire ; `htmx:wsConfigSend` en remplace le corps (`event.detail.messageBody`) par `{seq, select: …}`.

```html
<body hx-ext="ws" ws-connect="/ws"
      _="on htmx:wsBeforeMessage(event)
           halt the event
           set m to JSON.parse(event.detail.message)
           for key in Object.keys(m.props or {})
             …appliquer m.props[key] à l'élément et à la propriété de la clé
           end
         end">
  <fluent-label id="Label1">…</fluent-label>
  <fluent-button id="Button1" ws-send>…</fluent-button>
</body>
```

L'`id` est la cible du contrôle (`Label1`, dans une galerie `lblNom#@3`, à échapper par `CSS.escape`), comme en v1. Risque : _hyperscript est peu répandu et se lit mal au-delà de quelques lignes.

| | v1 React/Fluent | v2 htmx + _hyperscript |
|---|---|---|
| composants | `@fluentui/react-components` v9 | `<fluent-*>` Web Components |
| état | store miroir + `useSyncExternalStore` | le DOM, `set`/`tell` |
| remontée | `onClick` → WS | `ws-send` + `htmx:wsConfigSend` |
| build | Vite, node_modules | une page |

## Étapes du front

Chaque tranche est démontrable sur la fixture `Runtime`.

1. **Squelette** : client WS, store, registre, position absolue, textes, couleurs, clic aller-retour ; Screen, Rectangle, Label, Classic/Button, Classic/TextInput, Classic/Icon. Fait.
2. **Layout de l'app** ([Rendu](#rendu)) : fait — sous-fenêtre redimensionnable, échelle en Fixe, `resize` en Réactif, dimensions publiées par le moteur. Restent `App.Size`, `Screen.Size`, `Screen.Orientation` et la zone `ShowStatusBar`.
3. **Interaction complète** : saisie (`TriggerOutput`/`DelayOutput`, focus préservé), sélection de ligne de galerie, `viewport` au défilement, navigation, état `busy`. Reste du squelette : `DelayOutput` n'est pas géré (une frappe = un `input`) ; après une reconnexion, un champ peut garder sa valeur locale jusqu'à la réponse suivante.
4. **Layouts composés** : GroupContainer (auto-layout horizontal/vertical/stack/grid), Gallery (hauteur variable), Form/DataCard (colonnes, FluidGrid), DataTable. Le plus difficile : relevés dans Studio au fur et à mesure.
5. **Contrôles modernes** : registre Fluent v9 ; thème de l'app ([À combler](../ROADMAP.md#à-combler)).
6. **Look des classiques** : fiche de relevé par contrôle contre le player, CSS au plus près des mesures ; table complète des 180 icônes.
7. **Intégration** : le front servi par le runtime de dev (commande `preview`) ; puis, si la valeur est prouvée, la v2.

## À vérifier

- *Échelle en Fixe* : échelle uniforme avec letterbox quand `maintainAspectRatio` est vrai, étirement sur chaque axe sinon, et centrage du canvas — déduit du player, pas encore mesuré dans Studio. Idem du délai de 150 ms avant `resize` en Réactif (choix du front, pour ne pas noyer l'hôte pendant un glisser). Les tests portent sur les fonctions pures et le DOM : jsdom n'a pas de moteur de rendu.
- *Fluent WC et les contrôles modernes* : les Web Components couvrent-ils tout ce que React v9 couvre ? À lister avant de promettre la v2.
- *Licence* : Fluent UI est MIT ; les contrôles Power Apps eux-mêmes (rendu propriétaire, connecteurs, service) sont hors périmètre.

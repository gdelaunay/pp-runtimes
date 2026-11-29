# Tests du front

Vitest, environnement `node` par défaut, `jsdom` pour le montage DOM. `npm test` dans `frontend/react/`. [Retour](../frontend.md)

## Fichiers

| Fichier | Porte sur |
|---|---|
| `keys.test.ts` | clés de cellule et cibles : lecture, formatage, aller-retour |
| `store.test.ts` | application d'un lot, nouvel écran, `ack` d'un timer, numéros par cible, layout, thème et focus de l'app, notifications, bandeaux de `Notify` (pile, délai, fermeture) |
| `client.test.ts` | reconnexion et `close()`, forme de chaque message montant, effets d'un lot (`Launch`, `Copy`, `Download`, `Print`, bandeaux de `Notify` posés dans le store), données de `SaveData` (envoi à la connexion, `save` et `clear`, une entrée de `localStorage` par app) |
| `style.test.ts` | couleurs, styles de texte, bordure et fond selon `DisplayMode` |
| `input.test.ts` | rythme d'envoi de la saisie : immédiat, après pause (une seule valeur), flush avant le `change`, stop, délai changé en cours de frappe ; `triggerDelay` d'après `TriggerOutput` |
| `catalog.test.ts` | `REGISTRY` face au catalogue restauré du paquet `Pp.Canvas` (`catalog-file.ts`, lu après `dotnet build`) : chaque clé est un type réel du catalogue (un typo part en emprise pointillée sans rien dire), une vue par clé, chaque vue dans le fichier de sa famille |
| `scale.test.ts` | échelle, centrage, bornes de la sous-fenêtre |
| `theme.test.ts` | thème Fluent de l'app monté depuis le champ `theme` : rampe → `BrandVariants` (10…160), texte sur `Primary`, police, repli sur le défaut de Fluent |
| `i18n.test.ts` | langue du chrome : français de référence, anglais du catalogue avec les valeurs à leur place, toute autre langue en anglais, texte absent en français |
| `render.test.tsx` | projection d'un lot par `react-dom/server` : positions, textes, couleurs, `Visible`, `DisplayMode`, emprises, icônes, layout, erreurs ; focus et accessible : `tabindex` ramené à 0 ou à -1, `role="button"` d'un libellé atteignable, `aria-label`, `lang` (posé sur tous les contrôles rendus), nom de l'écran, `aria-live`, balise de titre, variables de l'anneau ; modes d'interaction des modernes : `View` porte `aria-disabled` ou `readOnly`, jamais `disabled` |
| `browser.test.tsx` | montage React dans jsdom, socket factice : clic, frappe, `change`, valeur locale face à un `ack` antérieur, entrée changée par l'app, saisie différée (dont un `ack` reçu pendant la pause), saisies modernes (rythme `TriggerOutput.Keypress`, nombre envoyé converti), reconnexion, `resize`, hauteurs rendues d'`AutoHeight` (un message par image, rien quand la hauteur publiée est la même) ; gestes d'un moderne en `View` (refusés, reste atteignable) et en `Disabled` (hors tabulation) ; sous-fenêtre : preset cliqué (échelle uniforme et letterbox), poignée lue par un faux `ResizeObserver`, ratio d'affichage (`±`, saisie directe et son brouillon, empreinte seule à changer), plafond de la scène sur la taille virtuelle, ratio borné par la scène ; `SetFocus` : `document.activeElement` sur la cible du lot, reposé sur la même cible à un autre lot, sans effet sur une cible absente du DOM |
| `transition.test.tsx` | `ScreenTransition` : copie de l'écran quitté sous l'entrant animé (`Cover`) ou dessus et animée (`UnCover`), retirée à la fin de l'animation ; rien sans transition |
| `api.test.ts` | HTTP de l'hôte : ouverture d'un chemin, dépôt des octets d'un `.msapp`, URL portant l'id et le chemin (`reload`, `close`, `browse`), refus du moteur rendu avec son message, réponse non-JSON réduite à son statut, moteur muet en `HostUnreachable` |
| `host.test.tsx` | choix de l'app avant le protocole : la seule app chargée se branche une fois, sans app la vue app se monte vide et rien n'est connecté, déposer un `.msapp` ouvre la page dessus |
| `explorer.test.tsx` | miettes (chemins Windows et POSIX, racines, troncature à 4) et panneau : liste des racines, descente, ouverture d'un dossier-app, un package s'ouvre au clic de sa ligne, reprise au dernier dossier visité, message de l'hôte et retour aux racines |
| `live.test.tsx` | bout-en-bout contre un runtime de dev réel : écran de départ, clic, navigation ; et le lot figé de `testdata.ts` (arbre, valeurs, layout, thème, focus) comparé à ce que le runtime publie |
| `testdata.ts` | lot de démarrage de la fixture `Runtime` (écran Accueil), recopié du runtime et vérifié par `live.test.tsx` — sauf `SYNTHETIC`, les contrôles écrits pour les tests : les vues modernes et familiales FluentV9 que la fixture ne porte pas, plus `Visible` faux et l'emprise d'un type non rendu |
| `test-setup.ts` | langue française pour tous les tests, quelle que soit celle de la machine |

## Lancer

- `npm test` : tout, `live.test.tsx` sauté sans `PP_DEV_WS`. Le script `pretest` construit `engine/src` au préalable : le catalogue des contrôles vient du paquet `Pp.Canvas` en fichiers libres, et c'est dans sa sortie que `catalog.test.ts` et `render.test.tsx` le lisent (`PP_CANVAS_CATALOG` pour un autre chemin). La CI joue les suites (`.github/workflows/`, lu par les deux forges), vertes sur les deux runners self-hosted ([ROADMAP](../../../ROADMAP.md#distribution)).
- `npm run test:live`, runtime de dev lancé sur la fixture `Runtime` (livrée par le paquet `Pp.Canvas.Fixtures` dans la sortie des tests de l'hôte, après un `dotnet build canvas/engine`) :

  ```
  dotnet run --project ../../engine/src -- dev ../../engine/tests/bin/Debug/net10.0/fixtures/apps/Runtime
  PP_DEV_WS=ws://localhost:5180/ws npm run test:live
  ```

- `npm run typecheck` : typage seul (`tsc --noEmit`, `strict` et `noUncheckedIndexedAccess` ; le script `build` l'inclus déjà).
- `npm run lint` : ESLint (config `eslint.config.js`, plat) avec les règles de `react-hooks` et celles de `typescript-eslint`, volontairement **sans** type-check — `tsc --noEmit` est déjà plus strict sur les types, et il tourne dans `build`. Le linter porte les règles de structure et de hooks que le serveur de langage de l'éditeur ne connaît pas ; il tourne dans `build`.
- `node scripts/i18n-test.mjs` (racine du dépôt) : chaque texte du chrome a sa traduction anglaise (ceux de l'hôte et de Dataworld aussi ; ceux du moteur sont vérifiés dans la lib).

## Méthode

- Projection statique pour ce qui se voit dans le HTML ; montage jsdom pour les effets, les hooks et les événements DOM. jsdom n'a pas de moteur de rendu : tailles et échelles se testent sur les fonctions pures (`scale.ts`), et dans le DOM on relit le facteur posé dans le `transform` plutôt que la chaîne sérialisée, que jsdom arrondit.
- Chaque montage est démonté après son test (`afterEach`) : les ids d'un test ne traînent pas dans le `document` du suivant.
- Ce que jsdom n'a pas est prêté : `ResizeObserver` faux pour exercer la poignée ; le `WebSocket` natif ne marche pas sous jsdom (socket factice injecté par la fabrique du `Client`).
- Saisie dans jsdom : setter `value` du prototype, puis un événement `input` (React suit `value` lui-même) ; sortie de champ par un `focusout` qui remonte (c'est ce que React écoute pour `onBlur`).
- Deux pièges de montage : les effets ne se flushent qu'après le premier rendu — attendre que les `ResizeObserver` prêtés existent avant de les déclencher ; et deux `setState` synchrones dans le même tour se recouvrent (le second garde la valeur du rendu courant) — un geste après l'autre se teste par deux clics séparés d'une attente.
- Ce qui est figé dans `testdata.ts` (éléments, valeurs, layout) doit rester ce que publie le runtime : le garde-fou de `live.test.tsx` le compare ; un cas qui a besoin d'un état que la fixture ne publie pas (`DisplayMode` `Disabled`) le pose lui-même.

## Étendre

- Nouveau contrôle : un cas dans `render.test.tsx`, avec ses propriétés dans `testdata.ts` (valeurs telles que le runtime les publie).
- Nouvel événement : sa forme dans `client.test.ts`, son envoi depuis l'UI dans `browser.test.tsx`.
- Nouveau texte du chrome : ``tr`…` ``, puis `node scripts/i18n-test.mjs --write` et son anglais dans `en.json`.

# Tests du front

Vitest, environnement `node` par défaut, `jsdom` pour le montage DOM. `npm test` dans `frontend/react/`. [Retour](../frontend.md)

## Fichiers

| Fichier | Porte sur |
|---|---|
| `keys.test.ts` | clés de cellule et cibles : lecture, formatage, aller-retour |
| `store.test.ts` | application d'un lot, nouvel écran, `ack` d'un timer, numéros par cible, layout, thème et focus de l'app, notifications |
| `client.test.ts` | reconnexion et `close()`, forme de chaque message montant |
| `style.test.ts` | couleurs, styles de texte, bordure et fond selon `DisplayMode` |
| `input.test.ts` | rythme d'envoi de la saisie : immédiat, après pause (une seule valeur), flush avant le `change`, stop, délai changé en cours de frappe |
| `scale.test.ts` | échelle, centrage, bornes de la sous-fenêtre |
| `theme.test.ts` | thème Fluent de l'app monté depuis le champ `theme` : rampe → `BrandVariants` (10…160), texte sur `Primary`, police, repli sur le défaut de Fluent |
| `render.test.tsx` | projection d'un lot par `react-dom/server` : positions, textes, couleurs, `Visible`, `DisplayMode`, emprises, icônes, layout, erreurs ; focus et accessible : `tabindex` ramené à 0 ou à -1, `role="button"` d'un libellé atteignable, `aria-label`, `lang` (posér sur tous les contrôles rendus), nom de l'écran, `aria-live`, balise de titre, variables de l'anneau ; modes d'interaction des modernes : `View` porte `aria-disabled` ou `readOnly`, jamais `disabled` |
| `browser.test.tsx` | montage React dans jsdom, socket factice : clic, frappe, `change`, valeur locale face à un `ack` antérieur, entrée changée par l'app, saisie différée (dont un `ack` reçu pendant la pause), saisies modernes (rythme `TriggerOutput.Keypress`, nombre envoyé converti), reconnexion, `resize` ; gestes d'un moderne en `View` (refusés, reste atteignable) et en `Disabled` (hors tabulation) ; sous-fenêtre : preset cliqué (échelle uniforme et letterbox), poignée lue par un faux `ResizeObserver`, ratio d'affichage (`±`, saisie directe et son brouillon, empreinte seule à changer), plafond de la scène sur la taille virtuelle ; `SetFocus` : `document.activeElement` sur la cible du lot, reposé sur la même cible à un autre lot, sans effet sur une cible absente du DOM |
| `live.test.tsx` | bout-en-bout contre un runtime de dev réel : écran de départ, clic, navigation ; et le lot figé de `testdata.ts` (arbre, valeurs, layout, thème, focus) comparé à ce que le runtime publie |
| `testdata.ts` | lot de démarrage de la fixture `Runtime` (écran Accueil), recopié du runtime et vérifié par `live.test.tsx` — sauf `SYNTHETIC`, les contrôles écrits pour les tests : les vues modernes et familiales FluentV9 que la fixture ne porte pas, plus `Visible` faux et l'emprise d'un type non rendu |

## Lancer

- `npm test` : tout, `live.test.tsx` sauté sans `PP_DEV_WS`.
- `npm run test:live`, runtime de dev lancé sur `engine/tests/fixtures/apps/Runtime` :

  ```
  dotnet run --project ../../engine/src -- dev ../../engine/tests/fixtures/apps/Runtime
  PP_DEV_WS=ws://localhost:5180/ws npm run test:live
  ```

- `npm run typecheck` : typage seul.

## Méthode

- Projection statique pour ce qui se voit dans le HTML ; montage jsdom pour les effets, les hooks et les événements DOM. jsdom n'a pas de moteur de rendu : tailles et échelles se testent sur les fonctions pures (`scale.ts`), et dans le DOM on relit le facteur posé dans le `transform` plutôt que la chaîne sérialisée, que jsdom arrondit.
- Chaque montage est démonté après son test (`afterEach`) : les ids d'un test ne traînent pas dans le `document` du suivant.
- Ce que jsdom n'a pas est prêté : `ResizeObserver` faux pour exercer la poignée ; le `WebSocket` natif ne marche pas sous jsdom (socket factice injecté par la fabrique du `Client`).
- Saisie dans jsdom : setter `value` du prototype, puis un événement `input` (React suit `value` lui-même) ; sortie de champ par un `focusout` qui remonte (c'est ce que React écoute pour `onBlur`).
- Deux pièges de montage vus à l'usage : les effets ne se flushent qu'après le premier rendu — attendre que les `ResizeObserver` prêtés existent avant de les déclencher ; et deux `setState` synchrones dans le même tour se recouvrent (le second garde la valeur du rendu courant) — un geste après l'autre se teste par deux clics séparés d'une attente.
- Ce qui est figé dans `testdata.ts` (éléments, valeurs, layout) doit rester ce que publie le runtime : le garde-fou de `live.test.tsx` le compare ; un cas qui a besoin d'un état que la fixture ne publie pas (`DisplayMode` `Disabled`) le pose lui-même.

## Étendre

- Nouveau contrôle : un cas dans `render.test.tsx`, avec ses propriétés dans `testdata.ts` (valeurs telles que le runtime les publie).
- Nouvel événement : sa forme dans `client.test.ts`, son envoi depuis l'UI dans `browser.test.tsx`.

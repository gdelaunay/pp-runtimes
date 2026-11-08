# Tests du front

Vitest, environnement `node` par défaut, `jsdom` pour le montage DOM. `npm test` dans `frontend/react/`. [Retour](../frontend.md)

## Fichiers

| Fichier | Porte sur |
|---|---|
| `keys.test.ts` | clés de cellule et cibles : lecture, formatage, aller-retour |
| `store.test.ts` | application d'un lot, nouvel écran, `ack` d'un timer, numéros par cible, layout, notifications |
| `client.test.ts` | reconnexion et `close()`, forme de chaque message montant |
| `style.test.ts` | couleurs, styles de texte, bordure et fond selon `DisplayMode` |
| `input.test.ts` | rythme d'envoi de la saisie : immédiat, après pause (une seule valeur), flush avant le `change`, stop, délai changé en cours de frappe |
| `scale.test.ts` | échelle, centrage, bornes de la sous-fenêtre |
| `render.test.tsx` | projection d'un lot par `react-dom/server` : positions, textes, couleurs, `Visible`, `DisplayMode`, emprises, icônes, layout, erreurs |
| `browser.test.tsx` | montage React dans jsdom, socket factice : clic, frappe, `change`, valeur locale face à un `ack` antérieur, entrée changée par l'app, saisie différée (dont un `ack` reçu pendant la pause), reconnexion, `resize` |
| `live.test.tsx` | bout-en-bout contre un runtime de dev réel : écran de départ, clic, navigation |
| `testdata.ts` | lot de démarrage de la fixture `Runtime` (écran Accueil), figé |

## Lancer

- `npm test` : tout, `live.test.tsx` sauté sans `PP_DEV_WS`.
- `npm run test:live`, runtime de dev lancé sur `engine/tests/fixtures/apps/Runtime` :

  ```
  dotnet run --project ../../engine/src -- dev ../../engine/tests/fixtures/apps/Runtime
  PP_DEV_WS=ws://localhost:5180/ws npm run test:live
  ```

- `npm run typecheck` : typage seul.

## Méthode

- Projection statique pour ce qui se voit dans le HTML ; montage jsdom pour les effets, les hooks et les événements DOM. jsdom n'a pas de moteur de rendu : tailles et échelles se testent sur les fonctions pures (`scale.ts`).
- Socket factice injecté par la fabrique du `Client` ; le `WebSocket` natif ne marche pas sous jsdom.
- Saisie dans jsdom : setter `value` du prototype, puis un événement `input` (React suit `value` lui-même).

## Étendre

- Nouveau contrôle : un cas dans `render.test.tsx`, avec ses propriétés dans `testdata.ts` (valeurs telles que le runtime les publie).
- Nouvel événement : sa forme dans `client.test.ts`, son envoi depuis l'UI dans `browser.test.tsx`.

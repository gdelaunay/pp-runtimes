# Frontend

Projette l'état d'une app servie par le runtime de dev, et renvoie les événements de l'utilisateur. Vite + React 19 + TypeScript, `frontend/react/` ; les chemins ci-dessous en partent. Ce qui est rendu : [support](support.md#rendu).

Deux voies, une origine pour le front : `npm run build` produit `dist/`, embarqué dans le moteur et servi par `pp-canvas dev` à la même origine que `/ws` ; `npm run dev` (Vite, 5173) tient la page en développement à chaud et proxie `/ws` vers le moteur.

Dépendances : `react`, `react-dom`, `@fluentui/react-components` v9 (`FluentProvider`), `@fluentui/react-icons` ; tests : `vitest`, `jsdom`.

## Flux

```
WebSocket ──▶ Client.onmessage ──▶ Store.apply(lot)
                                     │ statut (écran, layout, ack…) ; valeurs ; numéro de lot par cible
                                     ▼
              useStatus / useTarget ──▶ App ─ AppFrame ─ CurrentScreen ─ ControlNode ─▶ REGISTRY[type] ─▶ vue
vue (clic, frappe), AppFrame (taille) ──▶ Client.select / input / change / resize ──▶ WebSocket
```

## Modules

| Module | Fichiers | Doc |
|---|---|---|
| État et transport | `protocol.ts`, `keys.ts`, `store.ts`, `runtime.tsx`, `client.ts` | [state](frontend/state.md) |
| Rendu des contrôles | `render.tsx`, `controls.tsx`, `style.ts`, `a11y.ts`, `icons.ts`, `input.ts` | [rendering](frontend/rendering.md) |
| Sous-fenêtre de l'app | `frame.tsx`, `scale.ts`, `App.tsx`, `theme.ts` | [layout](frontend/layout.md) |
| Tests | `*.test.ts(x)`, `testdata.ts` | [testing](frontend/testing.md) |

Entrée : `main.tsx` crée un `Store` et un `Client` (branché sur sa propre origine, `ws(s)://location.host/ws` ; `VITE_WS_URL` en surcharge explicite), démarre le client et monte `App` sous `RuntimeProvider` ; `App` porte le `FluentProvider` (thème du chrome).

## Dépendances entre modules

- `protocol.ts`, `keys.ts`, `scale.ts`, `style.ts` : aucune dépendance (sauf types de `protocol.ts`).
- `store.ts` : `protocol`, `keys`. `client.ts` : `protocol`, `store`.
- `runtime.tsx` : `store`, `client` ; seul accès des composants au store et au client.
- `render.tsx`, `controls.tsx`, `frame.tsx` : `runtime`, `keys`, `style` ou `scale`.

## Conventions

- Le moteur est la seule source de l'état : pas d'affichage anticipé, pas d'évaluation, pas de catalogue ; seule exception, la valeur locale d'un champ pendant la frappe.
- Rien n'est singleton : store et client viennent du `RuntimeProvider`.
- Un composant lit l'état par `useStatus(sélecteur)` (statut global) ou `useTarget(cible)` puis `store.get(clé)` (valeurs d'un contrôle), jamais en s'abonnant à tout.
- Propriétés lues par un `Read` et converties par `num`, `bool`, `word`, `cssColor` : une valeur d'un autre type vaut `undefined`.
- Noms Power Apps conservés tels quels (types, propriétés, enums) ; commentaires et messages en français.
- Le chrome (bandeau, sous-fenêtre) est en composants Fluent v9 avec les tokens du thème, sans style propre hors mise en page (`index.css`) ; l'app rendue garde les styles calculés par le moteur, dans son propre `FluentProvider` monté depuis le champ `theme`.

## Où toucher pour…

| Besoin | Endroit |
|---|---|
| Nouveau contrôle | composant dans `controls.tsx` (ou un fichier par famille), entrée dans `REGISTRY` (`render.tsx`) |
| Style commun à des contrôles | `style.ts` |
| Focus, nom accessible, langue, anneau | `a11y.ts` (valeurs publiées → attributs) et `index.css` (`classicFocus`) |
| Icône classique | `CLASSIC_ICONS` (`icons.ts`) |
| Nouveau message du protocole | `protocol.ts` (types), `client.ts` (envoi) ou `store.ts` (réception), [protocole](protocol.md) |
| Champ d'état global | `Status` (`store.ts`), lu par `useStatus` |
| Sous-fenêtre, échelle, presets | `frame.tsx`, `scale.ts` |
| Thème du chrome (clair/sombre/auto) | `useTheme` (`theme.ts`) |
| Thème de l'app (rampe publiée par le moteur) | `appTheme`, `useAppTheme` (`theme.ts`), `theme` dans `App.tsx` |

## Tenir la doc à jour

- Un fichier par module dans `docs/frontend/` ; même plan : rôle en tête, **Fichiers**, une section par sujet, **Étendre**.
- Contrôle ou propriété rendu : [support](support.md#rendu). Point d'entrée qui change : « Où toucher pour… ».
- La doc décrit l'état courant, pas l'historique.

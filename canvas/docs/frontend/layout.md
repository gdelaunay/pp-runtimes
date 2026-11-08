# Sous-fenêtre de l'app

Affiche l'app dans une sous-fenêtre de la page, à l'échelle en Fixe, à la taille de la sous-fenêtre en Réactif. Le moteur tient `App.Width/Height` et `Screen.Width/Height` ([hosting](../engine/hosting.md)). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/App.tsx` | bandeau (connexion, écran, `busy`, `error`), `AppFrame` monté une fois `app` reçu |
| `src/frame.tsx` | `AppFrame` : sous-fenêtre, réglages, échelle, `resize` |
| `src/scale.ts` | fonctions pures : `fit`, `center`, `clamp` |

## AppFrame

- Monté avec une clé sur les dimensions de conception : sa taille part d'elles, et repart d'elles si elles changent.
- Taille de la sous-fenêtre : état React. Poignée native (`resize: both`), lue par un `ResizeObserver` ; champs en px ; presets (conception, téléphone, tablette, bureau). Bornée à 120 px (`clamp`).
- **Fixe** : canvas aux dimensions de conception, `transform: scale` d'après `fit`, placé par `center`.
- **Réactif** : canvas à la taille de la sous-fenêtre, sans échelle ; `client.resize` 150 ms après le dernier changement (suivi en direct pendant un glisser non relevé ; le délai reste un choix d'hôte), et à chaque nouveau `app` (le runtime relancé a oublié la taille).

## Échelle

| Fonction | Rôle |
|---|---|
| `fit(fenêtre, conception, ratio)` | échelle `{x, y}` : uniforme (`min`) si le ratio est verrouillé, par axe sinon |
| `center(fenêtre, canvas)` | décalage `{x, y}` qui centre le canvas dessiné (letterbox) |
| `clamp(valeur, min = 120)` | taille entière bornée ; non-nombre → minimum |

## Étendre

- **Preset** : une entrée dans `DEVICES` (`frame.tsx`).
- **Zone `ShowStatusBar`** : `layout.showStatusBar` est publié et reçu, rien n'est rendu : le player de bureau ne montre aucune bande et ne change `App.Height` avec le réglage activé (relevé). Le comportement sur l'appareil mobile, que le réglage vise, reste à relever.
- Règle d'échelle relevée dans Studio : `fit` et ses tests.

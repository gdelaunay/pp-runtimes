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
- **Réactif** : canvas à la taille de la sous-fenêtre, sans échelle ; `client.resize` à chaque changement, sans délai — le player suit `App.Width` en continu pendant le geste (relevé), et le `ResizeObserver` ne tire déjà qu'une fois par image (React regroupe les tailles d'un même tour : la dernière part) —, et à chaque nouveau `app` (le runtime relancé a oublié la taille).

## Échelle

| Fonction | Rôle |
|---|---|
| `fit(fenêtre, conception, ratio)` | échelle `{x, y}` : uniforme (`min`) si le ratio est verrouillé, par axe sinon |
| `center(fenêtre, canvas)` | décalage `{x, y}` qui centre le canvas dessiné (letterbox) |
| `clamp(valeur, min = 120)` | taille entière bornée ; non-nombre → minimum |

## Étendre

- **Preset** : une entrée dans `DEVICES` (`frame.tsx`).
- **Zone `ShowStatusBar`** : `layout.showStatusBar` est publié et reçu, rien n'est rendu : aucune bande et aucun effet sur `App.Height` avec le réglage activé, dans le player de bureau comme dans le player web en mode appareil téléphone (relevés). Son effet éventuel est propre à l'application mobile native, non mesurable ici ; non relevé en Fixe.
- Règle d'échelle relevée dans le player : `fit` et ses tests. Le player ne recalcule pas l'échelle en Fixe au redimensionnement de la fenêtre (confirmé trois fois) ; la sous-fenêtre de dev, elle, la recalcule — l'hôte est maître de la taille.

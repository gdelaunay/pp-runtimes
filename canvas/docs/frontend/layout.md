# Sous-fenêtre de l'app

La page hôte (chrome) et l'app qu'elle affiche dans une sous-fenêtre, à l'échelle en Fixe, à la taille de la sous-fenêtre en Réactif. Le moteur tient `App.Width/Height` et `Screen.Width/Height` ([hosting](../engine/hosting.md)). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/App.tsx` | `FluentProvider` du chrome puis celui de l'app (thème publié par le moteur), bandeau (nom de l'app, connexion, écran, `busy`, `error`), scène, titre de page `<nom> — Preview`, `AppFrame` monté une fois `app` reçu |
| `src/frame.tsx` | `AppFrame` : sous-fenêtre, réglages, échelle, `resize` |
| `src/theme.ts` | thème du chrome : palette Power Apps, mode clair/sombre/auto ; `appTheme`, `useAppTheme` : le thème Fluent de l'app, monté depuis le champ `theme` |
| `src/index.css` | mise en page du chrome et tokens ; les styles de l'app viennent du moteur |
| `src/scale.ts` | fonctions pures : `fit`, `center`, `clamp` |

Le chrome est en composants Fluent v9 (`Badge`, `Text`, `Spinner`, `MessageBar`, `ToggleButton`, `Divider`, `Label`, `Input`, `Button`), sans style propre hors mise en page. L'app rendue a son propre `FluentProvider`, thème de son moteur : ses couleurs restent celles du moteur, et elle reste claire quel que soit le thème du chrome.

## AppFrame

- Monté avec une clé sur les dimensions de conception : sa taille part d'elles, et repart d'elles si elles changent.
- Taille de la sous-fenêtre : état React. Poignée native (`resize: both`), lue par un `ResizeObserver` ; champs en px ; presets (conception, téléphone, tablette, bureau) en `ToggleButton`, enfoncé tant que la taille correspond. Bornée à 120 px (`clamp`).
- Échelle affichée quand elle diffère de 100 % (deux facteurs si le ratio n'est pas verrouillé).
- Bandes du letterbox : `--colorNeutralBackground5`, donc elles suivent le thème.
- Liseré de la sous-fenêtre en `outline`, hors de la boîte : la taille lue et rapportée est celle de l'app.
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
- **Thème du chrome** : palette et correctifs d'accent dans `theme.ts` ; le bouton du bandeau fait tourner `auto → clair → sombre` (choix persisté dans `localStorage`, `auto` suit `prefers-color-scheme`).
- **Thème de l'app** : `appTheme` monte les 16 teintes publiées en `BrandVariants` (`Darker70`…`Darker10` = 10…70, `Primary` = 80, `Lighter10`…`Lighter80` = 90…160), toujours en `createLightTheme` — un thème moderne Power Apps garde son canvas clair, quelle que soit la luminance de sa couleur principale ; `PrimaryForeground` (calculé par le moteur) va sur `colorNeutralForegroundOnBrand` et `colorNeutralStrokeOnBrand`, `Font` sur `fontFamilyBase`. Sans thème publié, ou rampe incomplète : le défaut de Fluent.
- **Zone `ShowStatusBar`** : `layout.showStatusBar` est publié et reçu, rien n'est rendu : aucune bande et aucun effet sur `App.Height` avec le réglage activé, dans le player de bureau comme dans le player web en mode appareil téléphone (relevés). Son effet éventuel est propre à l'application mobile native, non mesurable ici ; non relevé en Fixe.
- Règle d'échelle relevée dans le player : `fit` et ses tests. Le player ne recalcule pas l'échelle en Fixe au redimensionnement de la fenêtre (confirmé trois fois) ; la sous-fenêtre de dev, elle, la recalcule — l'hôte est maître de la taille.

# Sous-fenêtre de l'app

La page hôte (chrome) et l'app qu'elle affiche dans une sous-fenêtre, à l'échelle en Fixe, à la taille de la sous-fenêtre en Réactif. Le moteur tient `App.Width/Height` et `Screen.Width/Height` ([hosting](../engine/hosting.md)). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/App.tsx` | `FluentProvider` du chrome puis celui de l'app (thème publié par le moteur), bandeau (nom de l'app, connexion, écran, `busy`, `error`), scène, titre de page `<nom> — Preview`, `AppFrame` monté une fois `app` reçu |
| `src/frame.tsx` | `AppFrame` : sous-fenêtre et sa taille virtuelle, réglages (presets, champs, ratio d'affichage), plafond à la scène, échelle, `resize` |
| `src/confirm.tsx` | `ConfirmDialog` : la boîte de `Confirm` (`Dialog` Fluent au thème de l'app), ouverte par la question du moteur, fermée par la réponse (`client.answer`) |
| `src/transition.tsx` | `ScreenTransitionHost` : hôte de l'écran courant ; à l'arrivée d'un écran par une `ScreenTransition`, copie figée de l'écran quitté (prise avant la mise à jour) et animation des deux (Web Animations), copie retirée à la fin |
| `src/notices.tsx` | `Notices` : les bandeaux de `Notify` (`status.notices`), au look du player (`MessageBar` Fluent v8 : fond et icône par type), empilés par-dessus l'app en haut de la scène ; « Fermer » les retire (`store.dismissNotice`) |
| `src/errorbar.tsx` | `ErrorBar` : le bandeau d'erreur du chrome, partout le même — le refus de l'hôte sous le bandeau, l'erreur du runtime dans celui de l'app ; `MessageBar` dismissible à l'icône cercle rouge (celle de Power Apps, pas le losange de Fluent), mono-ligne à ellipse quand le conteneur est étroit. Texte à la taille du `MessageBar` player (12 px, comme les bandeaux de `Notify`) : tokens `--fontSizeBase300`/`--lineHeightBase300` surchargés, pas le 14 px par défaut de Fluent |
| `src/theme.ts` | thème du chrome : palette Power Apps, mode clair/sombre/auto ; `appTheme`, `useAppTheme` : le thème Fluent de l'app, monté depuis le champ `theme` |
| `src/index.css` | mise en page du chrome et tokens ; les styles de l'app viennent du moteur. `.phys` (empreinte à l'écran), `.box` (boîte virtuelle et ses `max-*`), `.canvas` (position et échelle dessinées) |
| `src/scale.ts` | fonctions pures : `fit`, `center`, `clamp` |

Le chrome est en composants Fluent v9 (`Badge`, `Text`, `Spinner`, `MessageBar`, `ToggleButton`, `Divider`, `Label`, `Input`, `Button`), sans style propre hors mise en page. Ses textes suivent la langue du navigateur (`i18n.ts`, [conventions](../frontend.md#conventions)). L'app rendue a son propre `FluentProvider`, thème de son moteur : ses couleurs restent celles du moteur, et elle reste claire quel que soit le thème du chrome.

## AppFrame

- Monté avec une clé sur les dimensions de conception : sa taille part d'elles, et repart d'elles si elles changent.
- Taille de la sous-fenêtre : état React, en pixels **virtuels** — ceux que voit le moteur. Poignée native (`resize: both`) lue par un `ResizeObserver`, champs en px, presets (`devices()` : téléphone 375 × 667, tablette 1024 × 768, bureau 1280 × 800, plus « Conception » aux dimensions de l'app) en `ToggleButton` enfoncé tant que la taille correspond. Bornée à 120 px (`clamp`).
- **Ratio d'affichage** : zoom visuel de la sous-fenêtre, 10 % à 400 % et au plus le ratio où la boîte remplit la scène (au-delà, `+` grisé, saisie ramenée au max), par `±` accrochés aux multiples de 5 (61 → `−` → 60, 61 → `+` → 65) ou par saisie directe — le brouillon s'affiche tel quel, la sortie du champ reprend la valeur normalisée. Le ratio ne change **jamais** la taille virtuelle : la boîte garde la sienne, `transform: scale(ratio)` la dessine à l'écran, et l'empreinte occupée (`phys`) vaut taille × ratio. Le panneau montre le ratio choisi, pas l'échelle calculée — les facteurs de `fit` ne se lisent que dans le `transform` du canvas.
- **Plafond de la scène** : un second `ResizeObserver` (sur `.boxwrap`) donne l'espace disponible ; l'empreinte ne le dépasse jamais — pas de débordement, pas de défilement de page. La taille virtuelle est bornée à `disponible / ratio` (`maxVirtual`) : poignées (`maxWidth`/`maxHeight` en CSS), champs, presets et tailles observées passent par `cap`, et un espace qui se réduit réduit la boîte sur-le-champ.
- Bandes du letterbox : `--colorNeutralBackground5`, donc elles suivent le thème.
- Liseré de la sous-fenêtre en `outline`, hors de la boîte : la taille lue et rapportée est celle de l'app.
- **Fixe** : canvas aux dimensions de conception, `transform: scale` d'après `fit`, placé par `center`.
- **Réactif** : canvas à la taille de la sous-fenêtre, sans échelle ; `client.resize` à chaque changement, sans délai — le player suit `App.Width` en continu pendant le geste ([support](../support.md#écran-et-sous-fenêtre)), et le `ResizeObserver` ne tire déjà qu'une fois par image (React regroupe les tailles d'un même tour : la dernière part) —, et à chaque nouveau `app` (le runtime relancé a oublié la taille). En Fixe, le moteur n'est pas prévenu du ratio comme de la taille de sous-fenêtre : `App.Width/Height` restent ceux de la conception.

## Échelle

| Fonction | Rôle |
|---|---|
| `fit(fenêtre, conception, ratio)` | échelle `{x, y}` : uniforme (`min`) si le ratio est verrouillé, par axe sinon |
| `center(fenêtre, canvas)` | décalage `{x, y}` qui centre le canvas dessiné (letterbox) |
| `clamp(valeur, min = 120)` | taille entière bornée ; non-nombre → minimum |

## Étendre

- **Preset** : une entrée dans `devices()` (`frame.tsx`).
- **Bornes du ratio** : `stepZoom` et le `Math.min(400, Math.max(10, …))` de la saisie directe (`frame.tsx`) ; la règle d'échelle elle-même est dans `scale.ts`.
- **Thème du chrome** : palette et correctifs d'accent dans `theme.ts` ; le bouton du bandeau fait tourner `auto → clair → sombre` (choix persisté dans `localStorage`, `auto` suit `prefers-color-scheme`).
- **Thème de l'app** : `appTheme` monte les 16 teintes publiées en `BrandVariants` (`Darker70`…`Darker10` = 10…70, `Primary` = 80, `Lighter10`…`Lighter80` = 90…160), toujours en `createLightTheme` — un thème moderne Power Apps garde son canvas clair, quelle que soit la luminance de sa couleur principale ; `PrimaryForeground` (calculé par le moteur) va sur `colorNeutralForegroundOnBrand` et `colorNeutralStrokeOnBrand`, `Font` sur `fontFamilyBase`. Sans thème publié, ou rampe incomplète : le défaut de Fluent.
- **Zone `ShowStatusBar`** : `layout.showStatusBar` est publié et reçu, rien n'est rendu — relevés et portée de la limite : [support](../support.md#écran-et-sous-fenêtre).
- Règle d'échelle : `fit` et ses tests. Le player ne recalcule pas l'échelle en Fixe au redimensionnement de la fenêtre ([support](../support.md#écran-et-sous-fenêtre)) ; la sous-fenêtre de dev, elle, la recalcule — l'hôte est maître de la taille.

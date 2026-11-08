# Fiche de dev — relevés Studio à faire

Note de travail, pas une doc d'état. Trois comportements du front sont **déduits du player, jamais mesurés** (consignés dans [canvas/ROADMAP.md](canvas/ROADMAP.md), section Pièges). Chaque relevé se fait dans Power Apps Studio (coédition activée, app de test) et dans le player d'une app publiée — méthode : [canvas/docs/references.md](canvas/docs/references.md#player-power-apps-observé).

Quand un relevé est fait : le comportement résultant va dans [canvas/docs/support.md](canvas/docs/support.md#rendu), l'état d'avancement dans [canvas/ROADMAP.md](canvas/ROADMAP.md), le détail de mise en œuvre dans [canvas/docs/frontend/layout.md](canvas/docs/frontend/layout.md) ou [rendering.md](canvas/docs/frontend/rendering.md), et la mention « déduit / approché » disparaît.

## 1. Hauteur de la zone `ShowStatusBar`

- **Question** : en Fixe comme en Réactif, que vaut la hauteur de la « zone de notifications de l'appareil » affichée au-dessus du canvas, et `App.Height` / `Screen.Height` la déduisent-elles ou non ?
- **Aujourd'hui** : le drapeau est lu du `.msapr` (`Msapr.Layout`), publié dans le champ `app` du message de démarrage ([canvas/docs/protocol.md](canvas/docs/protocol.md)), et **rien n'est rendu**. Le canvas occupe toute la sous-fenêtre.
- **Relevé** : une même app, `ShowStatusBar` activé puis désactivé (Studio → Paramètres → Affichage → « Afficher la zone de notifications de l'appareil ») ; mesurer en pixels la hauteur de la bande, et lire dans l'app `App.Height`, `Screen.Height` et `App.Size` (un libellé `=App.Height & " / " & Screen.Height`) dans les deux états, à deux tailles de fenêtre. Noter aussi ce que devient un contrôle posé en `Y=0`.
- **Ça change** : `frame.tsx` (bande au-dessus du canvas, hauteur en px ou en pourcentage de la sous-fenêtre), `scale.ts` si l'échelle se calcule sur la hauteur restante, `testdata.ts` et les cas de `render.test.tsx` / `browser.test.tsx` ; côté moteur, rien si `App.Height` n'est pas amputé — une ligne dans `Runtime.Layout` et un cas dans `RecalcTests.LayoutPublished` sinon.

## 2. Échelle du layout Fixe dans la sous-fenêtre

- **Question** : quand la sous-fenêtre n'a pas le ratio du canvas de conception, le player (a) réduit-il uniformément avec bandes (letterbox), (b) étire-t-il sur chaque axe, (c) rogne-t-il ? Et le canvas est-il centré ou collé en haut à gauche ?
- **Aujourd'hui** : `fit()` fait (a) si `DocumentLayoutMaintainAspectRatio` est vrai, (b) sinon, et `center()` centre le canvas dessiné. Ces deux règles ne sont pas mesurées.
- **Relevé** : une app Fixe, `Verrouiller le rapport hauteur/largeur` activé puis désactivé ; l'afficher dans le preview de Studio et dans le player à trois tailles de fenêtre (plus étroite, plus large, même ratio) ; mesurer la position du coin haut-gauche d'un contrôle connu (un Rectangle en `X=0, Y=0, Width=100, Height=100`) et sa taille affichée, pour en déduire l'échelle par axe et le placement. Vérifier aussi le sens de `DocumentLayoutScaleToFit` à false (Réactif) : le canvas doit prendre la taille de la fenêtre sans échelle — confirmer qu'aucune mise à l'échelle n'est appliquée non plus.
- **Ça change** : `scale.ts` (`fit`, `center`) et `scale.test.ts` ; `frame.tsx` si le placement n'est pas le centrage ; la ligne « Échelle de la sous-fenêtre » des Pièges de [canvas/ROADMAP.md](canvas/ROADMAP.md) devient un comportement relevé, et `docs/frontend/layout.md` « Étendre » perd son avertissement.

## 3. Rendu de `DisplayMode.View`

- **Question** : un contrôle en `View` change-t-il seulement de couleurs (`DisabledFill`, `DisabledColor`, `DisabledBorderColor`), ou aussi d'opacité, de curseur, de bordure ? Y a-t-il une différence visible entre `View` et `Disabled` sur un Label, un bouton, une saisie ?
- **Aujourd'hui** : `chromeStyle` rend `View` par une opacité arbitraire de 0,6, et `Disabled` par les couleurs `Disabled*` avec `cursor: not-allowed`. Marqué « approché, pas relevé » dans [canvas/docs/support.md](canvas/docs/support.md#rendu).
- **Relevé** : un écran avec trois paires de contrôles (Label, Classic/Button, Classic/TextInput) en `Edit`, `View` et `Disabled` (`DisplayMode: =If(...)` piloté par un bouton) ; mesurer couleur de texte, fond, bordure et opacité effective (capture + pipette, ou valeur calculée depuis le DOM du player), et noter ce qui change au survol dans chaque mode.
- **Ça change** : `style.ts` (`chromeStyle`, éventuellement `tone`), les cas « DisplayMode » de `style.test.ts` et `render.test.tsx`, et la ligne `DisplayMode` de `support.md#rendu`.

## Autres relevés déjà notés, pour mémoire

À ne pas dupliquer ici, ils ont leur place dans la doc : départager « ligne à la même position » et « ligne suivante » après une suppression ([canvas/docs/support.md](canvas/docs/support.md#galeries) ; les fiches de relevé ont été supprimées quand leurs résultats sont passés dans `support.md`) ; pagination d'une galerie sur une liste SharePoint et reprise à 100 quand `Items` change ; formules par défaut de `Screen.Width/Height/Size` et valeurs de `App.SizeBreakpoints` (voir le prompt moteur).

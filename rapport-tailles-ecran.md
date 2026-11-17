# Rapport tailles d'écran du type web

Objet : savoir si Power Apps connaît un type d'app `Web` (`DocumentAppType` du `Properties.json` d'un `.msapp`), que le portail ne sait pas créer (`form-factor=web` retombe sur un téléphone), et quels défauts Studio lui pose dans les règles de l'App (`MinScreenWidth`, `MinScreenHeight`, `SizeBreakpoints`). Référence : téléphone (`Phone`) 640 et `[1200, 1800, 2400]`, tablette (`DesktopOrTablet`) 320 et `[600, 900, 1200]`.

Matériel : deux copies de l'app « Relevés » (tablette, 1366 × 768, réactive), `DocumentAppType` passé de `DesktopOrTablet` à `Web` : **A** garde les trois règles (320, 320, `[600, 900, 1200]`), **B** les a retirées. Mesure par un label :

```
"MinW=" & App.MinScreenWidth & " MinH=" & App.MinScreenHeight & " Seuils=" & Concat(App.SizeBreakpoints, Value, ";") & " Size=" & Parent.Size & " W=" & App.Width & " H=" & App.Height & " Design=" & App.DesignWidth & "x" & App.DesignHeight
```

Terrain : make.powerapps.com, environnement « Développement » (gd-dev), Chrome sous Windows, 2026-11-17.

**En bref** : Studio accepte `DocumentAppType` = `Web`, le garde, et lui donne exactement les défauts et le comportement de la tablette (`MinScreenWidth` = 320, `MinScreenHeight` = 320, `SizeBreakpoints` = `[600, 900, 1200]`). Seule différence observée : l'onglet Affichage ne montre pas le champ « Taille ».

Méthode : le label `lblTailles` collé dans un écran vide (`Screen1`), avec un bouton `btnCopier` (`Copy(lblTailles.Text)`) ; valeurs copiées en aperçu ou dans le player, puis lues dans le presse-papiers. Le collage d'un écran entier sur le canevas est refusé : `(1,3) : error PA2101 : Unknown control type 'Screen'.`

## T1 — Ouverture

**Oui, les deux s'ouvrent, sans erreur ni avertissement.**

Import par Applications → Importer une application → À partir du fichier (.msapp). `TaillesWeb-A` et `TaillesWeb-B` s'ouvrent directement dans Studio, sans aucun message.

## T2 — Paramètres → Affichage

**Aucun type n'est affiché ; pas de champ « Taille », contrairement à la tablette.**

- `Web` (A et B) : Disposition de l'application « Réactif » (choix : Réactif, Fixe), Orientation « Paysage » (grisée en Réactif ; choix en Fixe : Paysage, Portrait), Verrouiller le rapport hauteur/largeur, Verrouiller l'orientation, Afficher la zone de notifications de l'appareil mobile. Aucune taille proposée, ni en Réactif ni en Fixe.
- Référence tablette (`Releves interface`, `DesktopOrTablet`, lecture seule) : mêmes champs, plus **Taille : « 16:9 Par défaut »** sous Orientation, affichée même en Réactif.

## T3 — `lblTailles` dans `TaillesWeb-A`

**Oui, les règles gardées sont celles affichées.**

Aperçu de Studio : `MinW=320 MinH=320 Seuils=600;900;1200 Size=4 W=1341 H=763 Design=1366x768`

## T4 — `lblTailles` dans `TaillesWeb-B`

**Sans règle, Studio pose les défauts de la tablette : 320, 320, `[600, 900, 1200]`.**

Le `Controls/1.json` de B n'a bien aucune règle `MinScreenWidth`, `MinScreenHeight`, `SizeBreakpoints` (les noms restent dans `ControlPropertyState`).

Aperçu de Studio : `MinW=320 MinH=320 Seuils=600;900;1200 Size=4 W=1341 H=763 Design=1366x768`

## T5 — Après enregistrement

**`DocumentAppType` reste `Web` ; Studio réécrit les trois règles avec les valeurs de la tablette.**

B enregistré sous « TaillesWeb-B » (17/11/2026 10:58:31), récupéré par `pac canvas download --name "TaillesWeb-B"` :

- `Properties.json` : `DocumentAppType` = `Web`, `DocumentLayoutWidth` = 1366, `DocumentLayoutHeight` = 768, `DocumentLayoutOrientation` = `landscape`.
- `Controls/1.json`, règles de l'App :

| Propriété | `InvariantScript` | `RuleProviderType` |
|---|---|---|
| `MinScreenHeight` | `320` | `Unknown` |
| `MinScreenWidth` | `320` | `Unknown` |
| `SizeBreakpoints` | `[600, 900, 1200]` | `Unknown` |

## T6 — Player publié, `TaillesWeb-B`

**Les seuils `[600, 900, 1200]` s'appliquent : `Size` passe de 1 à 4.**

Publié le 17/11/2026 11:01:11 ; `App.StartScreen` complété d'un cas `"Screen1"`, ouvert avec `?ecran=Screen1`.

| Fenêtre | Viewport | Valeur copiée |
|---|---|---|
| 1400 | 1342 | `MinW=320 MinH=320 Seuils=600;900;1200 Size=4 W=1341 H=817 Design=1366x768` |
| 1000 | 976 | `MinW=320 MinH=320 Seuils=600;900;1200 Size=3 W=975 H=678 Design=1366x768` |
| 700 | 676 | `MinW=320 MinH=320 Seuils=600;900;1200 Size=2 W=675 H=678 Design=1366x768` |
| 500 (516 effectifs, minimum de Chrome) | 492 | `MinW=320 MinH=320 Seuils=600;900;1200 Size=1 W=491 H=678 Design=1366x768` |

## T7 — Valeur réelle

**Sans objet : `Web` n'est ni refusé ni réécrit.**

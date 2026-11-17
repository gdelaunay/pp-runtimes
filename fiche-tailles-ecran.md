# Fiche tailles d'écran du type web — relevés Studio et player

Fiche de travail pour un relevé **sans contexte du dépôt**. Objet : savoir si Power Apps connaît un type d'app **web** (`DocumentAppType` du `Properties.json` d'un `.msapp`) et, si oui, les défauts que Studio pose pour lui. Rien ne se déduit de la doc : chaque réponse vient d'une mesure, sinon « non établi ».

Ce que le dépôt sait (relevé) : Studio écrit dans les règles de l'App, selon le type, `MinScreenWidth`, `MinScreenHeight` et `SizeBreakpoints` — téléphone (`Phone`) 640 et `[1200, 1800, 2400]`, tablette (`DesktopOrTablet`) 320 et `[600, 900, 1200]`. Le portail ne crée pas d'app web (`form-factor=web` retombe sur un téléphone) ; la valeur `Web` est **supposée**, c'est le premier point à vérifier.

## Les fichiers

Dans `fiche-tailles-ecran/`, deux copies de l'app « Relevés » (tablette, 1366 × 768, réactive), `DocumentAppType` passé de `DesktopOrTablet` à `Web` :

- **`TaillesWeb-A.msapp`** : règles de l'App gardées (`MinScreenWidth` = 320, `MinScreenHeight` = 320, `SizeBreakpoints` = `[600, 900, 1200]`).
- **`TaillesWeb-B.msapp`** : ces trois règles retirées — Studio doit les recalculer, ou les laisser vides.

Terrain : make.powerapps.com, environnement de dev gd-dev. Ouvrir chaque fichier par **Fichier → Ouvrir → Parcourir** (ou Applications → Importer une application canevas), puis coller cet écran (clic droit sur le canevas, Échap, clic, Ctrl+V) :

```yaml
- Tailles:
    Control: Screen
    Children:
      - lblTailles:
          Control: Label
          Properties:
            Text: |-
              ="MinW=" & App.MinScreenWidth & " MinH=" & App.MinScreenHeight & " Seuils=" & Concat(App.SizeBreakpoints, Value, ";") & " Size=" & Parent.Size & " W=" & App.Width & " H=" & App.Height & " Design=" & App.DesignWidth & "x" & App.DesignHeight
            Width: =Parent.Width
            Height: =120
```

## Questions

Pour chaque réponse : la valeur copiée (pas recopiée à l'œil), le terrain (aperçu de Studio, player publié), et une capture des paramètres d'affichage.

| # | Question |
|---|---|
| T1 | Studio ouvre-t-il `TaillesWeb-A` et `TaillesWeb-B` ? Message d'erreur ou d'avertissement, mot pour mot. |
| T2 | Paramètres → Affichage : quel type d'app Studio affiche-t-il (téléphone, tablette, autre) ? Quelles tailles proposées ? |
| T3 | `lblTailles` dans `TaillesWeb-A` : les règles gardées sont-elles celles affichées ? |
| T4 | `lblTailles` dans `TaillesWeb-B` : quelles valeurs Studio pose-t-il sans règle (`MinW`, `MinH`, `Seuils`) ? Ce sont les défauts du type, s'il le reconnaît. |
| T5 | Enregistrer puis rouvrir `TaillesWeb-B` (ou l'exporter, Fichier → Enregistrer sous → cet ordinateur) : que vaut `DocumentAppType` dans le `Properties.json` exporté, et quelles règles l'App porte-t-elle dans `Controls/1.json` (`MinScreenWidth`, `MinScreenHeight`, `SizeBreakpoints`) ? Studio a-t-il réécrit le type ? |
| T6 | Player publié, `TaillesWeb-B`, fenêtre à 500, 700, 1000 et 1400 px de large : `Size` et `W`. |
| T7 | Si `Web` est refusé ou réécrit : chercher la valeur réelle, par exemple dans un `.msapp` d'une app créée depuis un modèle web ou une page (Copilot, « Commencer par une conception de page »), et noter son `DocumentAppType`. |

## Rapport

Un fichier `rapport-tailles-ecran.md` à la racine : une section par question, verdict net puis preuve, terrain et date.

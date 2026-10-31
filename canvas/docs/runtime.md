# Runtime local des canvas apps (spécification — idée, pas implémenté)

> Note d'intention. Rien ici n'est codé. Le propos : consigner ce qui a été compris en explorant [microsoft/Power-Fx](https://github.com/microsoft/power-fx) — à savoir qu'un runtime local (et un lanceur de tests hors ligne) est **réaliste**, parce que les briques lourdes existent déjà, chez Microsoft en open source ou dans pp-toolkit.

## Le mythe à tuer : « il faudrait ré-implémenter Power Fx »

Non. Le **moteur** est open source. Le **format .msapr** est entièrement compris et roundtripé par pp-toolkit (`docs/tests.md` (pp-toolkit), `docs/canvas.md` (pp-toolkit)). Ce qui manque n'est pas un langage, c'est un **contexte d'exécution** : une mémoire de variables, des formules liées, un ordonnanceur. `RecalcEngine` (Microsoft.PowerFx.Interpreter) fournit déjà la quasi-totalité de ce contexte, y compris le caractère « réactif ».

## État des lieux des briques

### Déjà dans pp-toolkit (`engine/fx/`, 1022 l. de C#)

| Fichier | Rôle | Ce qu'il exploite de Power-Fx |
|---|---|---|
| `Program.cs` | pont stdin/stdout | — |
| `Model.cs` | modèle d'app en JSON (contrôles, formules, sources, enums) | — |
| `Types.cs` | chaînes du catalogue → `FormulaType` | `Core.Types` |
| `CanvasEngine.cs` | **hérite de `Engine`** : Self/Parent résolus, `Filter` multi-conditions | `Core.Binding` |
| `CanvasLibrary.cs` | **signatures** des fonctions canvas (Navigate, Notify, Choices…), **sans corps** | `Core.Functions` |
| `AppChecker.cs` | inférence + vérification statique des formules | `Core.Parser/Binding` |

**Tout est statique** : aucun fichier n'évalue une formule. `Microsoft.PowerFx.Interpreter` est référencé dans `PpFx.csproj` mais **aucun `using` ne l'exploite**. Le runtime est à 100 % devant nous, mais il est à moitié livré.

### Déjà open source chez Microsoft

Dans `src/libraries/Microsoft.PowerFx.Interpreter/` :

- **`RecalcEngine : Engine`** — « Holds a set of Power Fx variables and formulas. *Formulas are recalculated when their dependent variables change.* » C'est le moteur réactif. API pertinente :
  - `SetFormula(name, expr, Action<string, FormulaValue> onUpdate, …)` → enregistre une formule nommée et **recalc automatiquement** quand une dépendance change ; le callback `onUpdate` livre la nouvelle valeur.
  - `UpdateVariable(name, FormulaValue)` → muter un état déclenche les recalcs.
  - `Eval` / `EvalAsync(expressionText, …)` → exécuter une formule dans l'état courant.
  - `GetValue(name)` / `TryGetValue` → lire une valeur courante.
  - `Formulas` (map `SlotIndex → RecalcFormulaInfo`), `SymbolTable`, `SymbolValues` = la mémoire et le graphe de dépendances.
- **Implémentations déjà là** (dans `Functions/LibraryMutation.cs`) : `Collect`, `ClearCollect`, `Patch`, `PatchSingleRecord`, `PatchAggregate`, `Clear`. (Vérifié par `grep -l` : présents comme `*Impl : *Function, IFunctionInvoker`.)
- **`Microsoft.PowerFx.Types`** : `RecordValue`, `TableValue`, `NumberValue`… = simples conteneurs de données, **sans réseau**. Une source Dataverse ou SQL peut donc être un `TableValue` construit en mémoire.

### Le trou : les fonctions canvas propriétaires

Ce que Power Apps fait et que l'open source ne fournit **pas** (les noms existent dans le catalogue `Core` pour typer et binder, pas l'exécution) : `Set` / `SetVariable`, `UpdateContext`, `Navigate`, `Notify`, `Trace`, `Reset`, `Concurrent`, `Param`, `Launch`…

**Faible coût** : ce sont des effets simples à écrire —

- `SetVariable(x, e)` → `engine.UpdateVariable("x", eval(e))`
- `UpdateContext(...)` → idem en contexte local d'écran
- `Navigate(s, …)` → muter un état global « écran courant » + dérouler `OnVisible` / `OnHidden` des écrans (la seule qui mérite d'y réfléchir : cycle de vie)
- `Notify`, `Trace` → journaliser pour le rapport de tests

≈ 30 fonctions, quelques lignes chacune. La fonctionnalité intéressante n'est pas le langage, c'est l'effet sur l'environnement — donc du code applicatif, pas du compilateur.

### `Microsoft.PowerFx.Connectors` ne sert pas à ça

Vérifié : c'est un **client OData / HTTP** (`PowerPlatformConnectorClient`, `OData/`, `Tabular/`, `Execution/HttpFunctionInvoker.cs`) vers de vrais endpoints Dataverse / Power Platform. Pas de mode « CSV local ». **Et ce n'est pas nécessaire** : brancher une table depuis un CSV passe par `TableValue.NewTable(type, records)` + `UpdateVariable("Orders", …)`. Les schémas YAML de tables existent déjà (`tables/*.yaml`, `docs/tables.md` (pp-toolkit)) → types de colonnes connus → fixture déterministe, hors ligne, CI-friendly.

## Deux produits possibles

### A. Lanceur de tests local — `pp apps tests run`

Pas de réactif, pas de rendu : dérouler les étapes dans l'ordre sur un `RecalcEngine` qui garde l'état entre les appels.

1. Charger le `.msapr` : arbre des contrôles → `SetFormula` pour chaque propriété (ou les formules nécessaires au test, au minimum), sources de données → `TableValue` (fakes depuis CSV ou fixtures, vrais connecteurs plus tard).
2. Écrire dans l'`RecalcEngine` les variables initiales.
3. Pour chaque étape, `EvalAsync(step.Formula)` dans un contexte qui implémente les fonctions de test : `Assert(cond, msg)` enregistre pass/fail, `Select(btn)` déclenche `OnSelect` du bouton, `SetProperty(C.P, v)` écrase une formule, `Trace` journalise.
4. Rapport (JUnit / JSON).

Économise un pipeline : plus besoin de publier et d'ouvrir un Playwright sur le play link. C'est le **noyau** du runtime complet ci-dessous, sans le frontend. Sous-ensemble atteignable en premier : les tests purement locaux (variables, collections, assertions sur `Label.Text`), sans connecteur.

### B. Runtime complet, avec frontend

```
apps/<App>/tests/*.yaml  +  apps/<App>/<App>.msapr
                    ↓
    ┌───────────────────────────────┐
    │     Runtime (C#)              │
    │  Control Tree (msapp/…)       │
    │  + RecalcEngine               │  ← brancher sur CanvasEngine
    │  + fonctions canvas à écrire  │  ← ~30 effets
    │  + sources CSV ↔ TableValue   │
    │  + event loop (OnSelect…)     │
    └───────────────┬───────────────┘
                    ↓
                 onUpdate → WebSocket → front React (Fluent UI)
```

Le frontend réactif se branche directement sur le callback `onUpdate` de `SetFormula` : chaque dépendance qui bouge fire le callback, le serveur pousse `(name, value)` sur un WebSocket, le front met à jour son state. Pas d'observable magique, pas de virtual DOM particulier : « Excel qui recalcule une cellule », comme dit la doc Power Fx. Le mapping inverse (clic → `Eval("Button1.OnSelect")`) est un `POST /event`. `Select(...)` des tests appelle le même chemin.

`pp apps preview` : runtime + front ; `pp apps tests run` : le même runtime, tête en bas, sans front, avec les étapes de tests en entrée.

## Frontend (HyperpowerApps — nom de travail)

> Plan détaillé React / htmx / _hyperscript : [docs/frontend.md](frontend.md).

Le frontend est **le morceau le moins risqué** du projet, pas le plus dur. Deux briques le rendent réaliste à court terme, et une limite de scope les conditionne.

**La limite de scope, d'abord — « modern controls only ».** Power Apps a deux jeux de contrôles. Le MVP ne reprend que les **contrôles modernes**, ceux que Microsoft construit sur **Fluent** (mêmes jetons, mêmes composants que la suite Fluent). C'est cette restriction qui rend le rendu bon marché ; les contrôles *classiques* (encore le défaut de beaucoup d'apps) ne sont pas Fluent et se rendraient différemment. À assumer comme une limite écrite, pas comme un obstacle.

**1. Le renderer est presque déjà écrit.** Le catalogue des contrôles modernes → composants est un mapping quasi 1:1, pas une réécriture : `@fluentui/react-components` v9 fournit Button, TextField, Dropdown, ComboBox, Checkbox, Toggle, Slider, SpinButton, Rating… ; Gallery / Form / Table se montent avec les primitives Fluent existantes. Le coût est du **câblage** (props du contrôle → props Fluent, aller par `SetFormula`, retour par `onUpdate`), des semaines — pas des mois de création. Ce qui reste du travail, c'est la **sémantique runtime** (focus, sélection, navigation d'écran, effet des fonctions canvas, délégation sur les vraies données), pas l'habillage.

**2. Les Fluent Web Components sont le dénominateur commun des deux fronts.** `@fluentui/web-components` (v2+) sont **agnostiques du framework** : les mêmes `<fluent-*>` se rendent identiques depuis React et depuis htmx. Autrement dit **on n'écrit pas le renderer deux fois** — les deux frontends sont des clients du même composant customElement. C'est la véritable couche d'abstraction, et elle est livrée par le design system Fluent.

Le « modern only » est précisément ce qui rend les deux points vrais.

**3. htmx n'est pas cantonné au swap HTML : on peut l'abonner au flux d'état.** htmx 2 a une extension WebSocket (`ws-send`) et surtout des événements (`htmx:wsAfterMessage`) qui livrent le message **brut** : rien n'oblige à injecter du HTML. Le modèle « React low-tech » — un WebSocket qui envoie des paquets de données que `_hyperscript` applique sur des nœuds `<fluent-*>` déjà en place — est légitime :

```
WS  →  { name: "Label1.Text", value: "Bonjour Bob" }
       _hyperscript : on message set @text of #label1 to it.value
```

Ça colle exactement au `onUpdate` de `RecalcEngine`, **qui est déjà un flux de diffs d'état natif** (une dépendance bouge → la valeur recalculée sort). Le front React (state-diff) comme le front htmx (abonnement) consomment le même `onUpdate`. Le pont est commun aux deux.

**Seuils révisés.** Le coût du frontend chute, et la vraie difficulté reste la pile d'exécution. Le **test runner sans rendu** se justifie d'autant plus : il valide le morceau dur (`RecalcEngine` + les ~30 fonctions à effets) avant que le « joli », devenu presque gratuit, n'ait de l'importance.

## Ce qu'il reste à écrire (dans l'ordre de difficulté)

1. **Switch `Engine` → `RecalcEngine`** dans `CanvasEngine.cs` (une ligne de base class ; garder la config Studio — `Krafs.Publicizer` est déjà là pour les membres internes).
2. **~30 implémentations de fonctions canvas** avec effet sur l'état (`Set`, `Navigate`, `UpdateContext`, `Notify`, `Trace`, `Reset`, `Concurrent`, `Param`…) — signatures déjà dans `CanvasLibrary.cs`.
3. **Mapping contrôles → formules** : lire `msapp/Controls/*.json`, `SetFormula("Label1.Text", …)` pour chaque propriété avec sa formule (le parsing de l'arbre est déjà fait par `AppChecker.cs`, en sens inverse).
4. **Boucle d'événements** : exposer un chemin `OnSelect` / `OnChange` évaluable ; pour les tests, chaque étape en déclenche un.
5. **Sources de données** : fixture CSV / tableau en mémoire → `TableValue` + `UpdateVariable`. Les connecteurs Dataverse plus tard (Dataverse live pour l'intégration, fakes pour l'offline / CI).
6. **Frontend** *(moderne seulement, Fluent)* : mapping contrôle → `<fluent-*>` / composant Fluent, `SetFormula` pour descendre les props, callback `onUpdate` → WebSocket pour les faire remonter. Les Web Components Fluent autorisent à livrer le même rendu en React (v1) et en htmx (v2 low-tech) sans réécrire le renderer.

## Pièges

- **Fonctions `*` non typées** : `Assert`, `SetProperty`, `Trace`, `TestCaseInfo`… absents de `engine/fx/` → à ajouter à `CanvasLibrary.cs` (signatures) et aux tests d'abord (`docs/tests.md` « Limites »).
- **Délégation OData** : une formule `Filter(Orders, …)` sur un faux ne se délègue pas comme Dataverse. Les fakes doivent respecter la sémantique, ou le test devient faux-positif. Ce n'est pas un obstacle, c'est une exigence d'implémentation des fakes.
- **Rendu : limité aux contrôles modernes.** Les contrôles *classiques* ne sont pas Fluent : une app qui en utilise se rendra mal en MVP. C'est une limite de scope assumée (voir « Frontend »), pas une difficulté — mais elle borne la parité. Le vrai travail restant est la sémantique runtime (focus, sélection, navigation), pas les composants.
- **`engine/fx` est en C# .NET 10** : les briques `RecalcEngine`/`Connectors` aussi (net8+), cohérent — mais le pont Node↔.NET est aujourd'hui `spawnSync` sur un binaire compilé ; un runtime long-temps-vivant avec un front exige un process serveur, pas un aller-retour par commande.

## Et autour (purement prospectif)

*Section à lire comme une exploration, pas une position. Les questions de licence Microsoft sont changeantes et relèvent d'une lecture de la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence), pas de cette note.*

Un runtime local lèverait une limite du modèle hébergé : des apps **hors cloud Microsoft** (CI, air-gapped, edge, usines sans connexion), qui n'ont pas de licence *par utilisateur Power Apps* à proprement parler — rien ne tourne sur leur plateforme. Le moteur Power Fx est MIT : l'utiliser pour un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker, le service managé (play links, gateway). Un produit qui n'imbrique aucune de ces couches reste dans son assiette.

Branche Dataverse directe (Application User / Web API), hors Power Apps : facturation *capacity* (stockage, appels) côté client, sans la ligne « licence Premium par utilisateur » si — et seulement si — la clause de licence Microsoft ne l'exige pas pour un consommateur custom. C'est **précisément** le point à trancher par une vraie lecture des terms avant d'en faire le moindre argument commercial. Un écart de prix avec Microsoft ne viendrait pas d'un rabais mais d'un modèle de coût différent (on ne vend pas de l'hosting ; il est déjà chez le client) — deux produits différents, pas une remise.

## Docs utiles

- `docs/overview.md` (repo Power-Fx) : « *spreadsheet-like formulas* », « *recalculates automatically* », « *always live* » — décrit le comportement du runtime, pas juste le langage.
- `docs/imperative.md` : `Set`/`Collect`/`Patch` comme langage impératif sur données en mémoire (le modèle mental des tests).
- `Microsoft.PowerFx.Connectors-explained.md` : la lib Connectors vue pour ce qu'elle est (client HTTP), pas comme un connecteur local.
- `docs/tests.md` : limites actuelles des tests (exécution locale non documentée par Microsoft, Test Engine déprécié depuis avril 2026) — que ce runtime lèverait.

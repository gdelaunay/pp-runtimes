# Runtime local des canvas apps

Exécuter une canvas app hors du cloud Microsoft, sur le moteur Power Fx open source (MIT). Aujourd'hui le moteur exécute les tests Test Studio d'une app, sans rendu ; le reste (données, composants, rendu, serveur) est à faire. Les briques lourdes existent déjà, chez Microsoft en open source ou dans ce dépôt : un runtime local est **réaliste**.

## Le mythe à tuer : « il faudrait ré-implémenter Power Fx »

Non. Le **moteur** est open source. Le **format .msapr** est entièrement compris et roundtripé par pp-toolkit (`docs/tests.md` (pp-toolkit), `docs/canvas.md` (pp-toolkit)). Ce qui manque n'est pas un langage, c'est un **contexte d'exécution** : une mémoire de variables, des formules liées, un ordonnanceur. `RecalcEngine` (Microsoft.PowerFx.Interpreter) fournit déjà la quasi-totalité de ce contexte, y compris le caractère « réactif ».

## État actuel

Le moteur (`engine/`, C# .NET 10, `Microsoft.PowerFx.Core` et `Interpreter` 1.8.1) charge une app, type ses formules et exécute ses tests Test Studio. Une couche par dossier de `engine/src/` :

| Dossier | Rôle |
|---|---|
| `Model/` | app chargée : éléments (App, écrans, composants, contrôles) et leurs formules, sources de données, enums |
| `Loading/` | lecture de l'app : `Src/*.pa.yaml` (YamlDotNet), `.msapr` (sources Dataverse, choix), catalogue des contrôles (`reference/`, embarqué) |
| `Typing/` | ce que Studio ajoute au moteur : fonctions canvas (`CanvasLibrary`), Self/Parent et `Filter` multi-conditions (`StudioEngine`), types du catalogue et de Dataverse (`Types`), inférence des variables, collections et lignes de galerie (`AppTypes`) |
| `Execution/` | `Runtime` : état, évaluation des formules, fonctions canvas à effets (`ICanvasHost`) ; réécritures pour le moteur standard (`FormulaRewriter`) |
| `Testing/` | lecture de `tests/*.yaml`, exécution des suites et des cas, rapport |
| `Program.cs` | CLI `pp-canvas test <app>` |

`engine/tests/` : tests xUnit sur trois apps (`fixtures/apps`) : `Runtime`, écrite pour le moteur ; `TestStudio` et `Dataverse`, copiées de pp-toolkit avec leur `.msapr`.

```
dotnet run --project engine/src -- test <dossier de l'app>   # joue tests/*.yaml
dotnet test engine                                           # tests du moteur
```

**Fonctionnement.** Studio ne déclare aucun type : `AppTypes` les déduit de toutes les formules de l'app (et des tests), par passes successives, avec `StudioEngine`. L'évaluation se fait ensuite sur le moteur standard (`Engine`, pas `RecalcEngine`) avec ces symboles : chaque contrôle est un `RecordValue` dont les propriétés sont évaluées à chaque lecture. Pas de graphe de dépendances ni de notification de changement, ce qui suffit sans rendu ; le rendu aura besoin d'`onUpdate` (voir « Ce qu'il reste à écrire »). Chaque cas de test part d'une app neuve.

**Pris en charge.**

- Propriétés des contrôles : formule, défaut du catalogue, valeur saisie par `SetProperty`, sortie d'un contrôle de saisie initialisée par son entrée (`Text` ← `Default`…) ; `Self`, `Parent`, formules nommées de `App.Formulas`.
- `App.OnStart`, écran de départ, `Set`, `UpdateContext`, `Navigate` et `Back` (`OnVisible` / `OnHidden`, contexte), `Select`, `Reset`, `Notify`, `Trace`, `Assert`, `SetProperty`, `Collect`, `ClearCollect`, `Patch`, `Remove`, `Filter` à plusieurs conditions.
- Sans effet : `Launch`, `Copy`, `Download`, `Print`, `Exit`, `SetFocus`, `RequestHide`, `Concurrent` ; `Param` vide. Les autres fonctions canvas donnent une erreur « non pris en charge ».
- Tables Dataverse de l'app (`.msapr`) : typées (colonnes, choix, lookups), vides en mémoire.

**Écart connu.** `Set(v, {a: 1}); Set(v, {b: 2})` : Studio type `v` par l'union des champs, que le `Set` du moteur refuse ensuite pour un record incomplet (cas « écart connu » de l'app `Dataverse`). À traiter par un `Set` canvas qui complète le record.

Le runtime de tests de pp-toolkit (`engine/`, d'où vient ce code) couvre en plus les galeries, les formulaires, les listes de choix et les contrôles de saisie modernes (`RuntimeControls.cs`) : à reprendre ici.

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

### Les fonctions canvas propriétaires

Ce que Power Apps fait et que l'open source ne fournit **pas** (les noms existent dans le catalogue `Core` pour typer et binder, pas l'exécution) : `Navigate`, `Notify`, `UpdateContext`, `Reset`, `Select`, `SubmitForm`, `Concurrent`, `Param`, `Launch`… Ce sont des effets sur l'environnement, donc du code applicatif, pas du compilateur : `CanvasLibrary` déclare la signature, `Runtime.InvokeAsync` l'effet. `Set` est une fonction du moteur ; `Collect`, `Patch`, `Remove` aussi (`LibraryMutation.cs`).

Restent, parmi les ~50 signatures de `CanvasLibrary` : `SubmitForm` et les fonctions de formulaire, `Concurrent` (séquentiel suffirait), `User`, `Errors`, `Revert`, `Relate` / `Unrelate`, `SaveData` / `LoadData`, `Launch` et `Param` avec des valeurs configurables, `Choices` et `DataSourceInfo` sur les vraies colonnes.

### `Microsoft.PowerFx.Connectors` ne sert pas à ça

Vérifié : c'est un **client OData / HTTP** (`PowerPlatformConnectorClient`, `OData/`, `Tabular/`, `Execution/HttpFunctionInvoker.cs`) vers de vrais endpoints Dataverse / Power Platform. Pas de mode « CSV local ». **Et ce n'est pas nécessaire** : brancher une table depuis un CSV passe par `TableValue.NewTable(type, records)` + `UpdateVariable("Orders", …)`. Les schémas YAML de tables existent déjà (`tables/*.yaml`, `docs/tables.md` (pp-toolkit)) → types de colonnes connus → fixture déterministe, hors ligne, CI-friendly.

## Deux produits possibles

### A. Lanceur de tests local : fait

Pas de réactif, pas de rendu : les étapes d'un cas sont déroulées dans l'ordre sur l'état d'une app neuve (`TestRunner`). `Assert(cond, msg)` enregistre pass/fail, `Select(btn)` joue `OnSelect`, `SetProperty(C.P, v)` fixe une valeur saisie, `Trace` journalise ; rapport JSON par cas. Plus besoin de publier ni d'ouvrir un Playwright sur le play link. C'est le **noyau** du runtime complet ci-dessous, sans le frontend. Reste : rapport JUnit, données de test.

### B. Runtime complet, avec frontend

```
apps/<App>/tests/*.yaml  +  apps/<App>/<App>.msapr
                    ↓
    ┌───────────────────────────────┐
    │     Runtime (C#)              │
    │  Control Tree (msapp/…)       │
    │  + RecalcEngine               │  ← avec la config d'AppTypes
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

1. **Contrôles** : reprendre de pp-toolkit (`engine/fx/RuntimeControls.cs`) galeries, formulaires, listes de choix, saisie moderne ; compléter : composants, timers, validation des formulaires (`Valid`), galeries imbriquées, `App.ActiveScreen`.
2. **Sources de données** : lignes chargées depuis un CSV ou un JSON → `TableValue`, typées d'après `tables/*.yaml` (choix, lookups, relations, clés pour `Patch`). Connecteurs Dataverse plus tard (live pour l'intégration, fakes pour l'offline / CI).
3. **Fonctions canvas restantes** (voir « Les fonctions canvas propriétaires »).
4. **Réactivité** : passer à `RecalcEngine` (`SetFormula` pour chaque propriété, callback `onUpdate`) ou suivre les dépendances soi-même ; garder la config Studio d'`AppTypes` (`Krafs.Publicizer` donne accès aux membres internes du moteur).
5. **Serveur** : process qui reste lancé (ASP.NET Core), avec un chemin d'événement (`OnSelect` / `OnChange` évaluables) et un WebSocket ; aujourd'hui la CLI joue les tests et s'arrête.
6. **Frontend** *(moderne seulement, Fluent)* : mapping contrôle → `<fluent-*>` / composant Fluent, `SetFormula` pour descendre les props, callback `onUpdate` → WebSocket pour les faire remonter. Les Web Components Fluent autorisent à livrer le même rendu en React (v1) et en htmx (v2 low-tech) sans réécrire le renderer.

## Pièges

- **Délégation OData** : une formule `Filter(Orders, …)` sur un faux ne se délègue pas comme Dataverse. Les fakes doivent respecter la sémantique, ou le test devient faux-positif. Ce n'est pas un obstacle, c'est une exigence d'implémentation des fakes.
- **Rendu : limité aux contrôles modernes.** Les contrôles *classiques* ne sont pas Fluent : une app qui en utilise se rendra mal en MVP. C'est une limite de scope assumée (voir « Frontend »), pas une difficulté — mais elle borne la parité. Le vrai travail restant est la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (purement prospectif)

*Section à lire comme une exploration, pas une position. Les questions de licence Microsoft sont changeantes et relèvent d'une lecture de la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence), pas de cette note.*

Un runtime local lèverait une limite du modèle hébergé : des apps **hors cloud Microsoft** (CI, air-gapped, edge, usines sans connexion), qui n'ont pas de licence *par utilisateur Power Apps* à proprement parler — rien ne tourne sur leur plateforme. Le moteur Power Fx est MIT : l'utiliser pour un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker, le service managé (play links, gateway). Un produit qui n'imbrique aucune de ces couches reste dans son assiette.

Branche Dataverse directe (Application User / Web API), hors Power Apps : facturation *capacity* (stockage, appels) côté client, sans la ligne « licence Premium par utilisateur » si — et seulement si — la clause de licence Microsoft ne l'exige pas pour un consommateur custom. C'est **précisément** le point à trancher par une vraie lecture des terms avant d'en faire le moindre argument commercial. Un écart de prix avec Microsoft ne viendrait pas d'un rabais mais d'un modèle de coût différent (on ne vend pas de l'hosting ; il est déjà chez le client) — deux produits différents, pas une remise.

## Docs utiles

- `docs/overview.md` (repo Power-Fx) : « *spreadsheet-like formulas* », « *recalculates automatically* », « *always live* » — décrit le comportement du runtime, pas juste le langage.
- `docs/imperative.md` : `Set`/`Collect`/`Patch` comme langage impératif sur données en mémoire (le modèle mental des tests).
- `Microsoft.PowerFx.Connectors-explained.md` : la lib Connectors vue pour ce qu'elle est (client HTTP), pas comme un connecteur local.
- `docs/tests.md` : limites actuelles des tests (exécution locale non documentée par Microsoft, Test Engine déprécié depuis avril 2026) — que ce runtime lèverait.

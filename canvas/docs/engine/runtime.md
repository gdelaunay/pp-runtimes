# Runtime (noyau)

Évalue les formules d'une app sur `RecalcEngine`, porte l'état d'une exécution, exécute les fonctions canvas. `Runtime` est une classe `partial` : le noyau est ici, le reste dans [controls](controls.md), [tables](tables.md), [delegation](delegation.md), [connectors](connectors.md). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Execution/Runtime.cs` | état, évaluation, propriétés, `InvokeAsync` (fonctions canvas à effets) |
| `Execution/Runtime.Functions.cs` | `InvokeMoreAsync` : autres fonctions canvas |
| `Execution/ControlRecord.cs` | valeur d'un contrôle dans les formules |
| `Execution/FormulaRewriter.cs` | réécritures avant exécution |

## Modèle d'exécution

- `RecalcEngine` **sans recalcul** (pas de `SetFormula`) : il n'expose que les fonctions implémentées. Pas de graphe de dépendances ni de notification : chaque propriété est évaluée à chaque lecture.
- Chaque contrôle, écran et l'App est un `ControlRecord` (`RecordValue`) : `TryGetField` appelle `Runtime.PropertyAsync`.
- Types : ceux d'`AppTypes` ([typing](typing.md)). `Runtime` complète la config par `CanvasLibrary.AddRuntimeFunctions` et ajoute la transformation d'IR `Delegation`.
- `Runtime` implémente `ICanvasHost`, `IConnectorHost`, `ITracer`.

## RunContext

Réglages d'une exécution, fournis par [testing](testing.md) ou `Program` :

| Champ | Sens |
|---|---|
| `Data` | lignes de test par table (format de `ITableStore`) |
| `User` | champs de `User()` (`FullName`, `Email`, `Image`, `EntraObjectId`) |
| `Params` | valeurs de `Param(nom)` |
| `Store` | `Func<DataSource, ITableStore?>` : source des lignes ; absente, ou `null` pour une table : `MemoryStore` sur `Data` |
| `Connectors` | `IConnectorService` ; absent : `SimulatedConnectors.Empty` (tout appel en erreur) |

## État

Réinitialisé par `Reset()` (à chaque cas de test) : `_globalValues` (variables, collections, tables), `_contextValues` (par écran), `_overrides` (valeurs saisies), historique de navigation, `CurrentScreen`, `Traces`, `Notifications`, `Launches`, `AssertFailures`, stockage `SaveData`, erreurs de sources, état des contrôles (`ResetControls`). Variables et collections vides, tables rechargées depuis leur source, horloge à 0.

`StartAsync()` : `App.OnStart`, écran de départ (`App.StartScreen`, sinon le premier), `OnVisible`. Renvoie le texte de l'erreur.

## Évaluation

`EvalAsync(owner, text, behavior, expected, locals?, rowScope = true)` :

1. Profondeur > `MaxDepth` (64) : erreur.
2. `locals` : à défaut, `ThisItem` de la galerie / du formulaire de `owner` (`ItemScope`, ou `OuterScope` si `rowScope` est faux).
3. Compilation mise en cache, clé = écran, élément, comportement, type attendu, type des locals, texte (`Compile`) : `FormulaRewriter.Rewrite` → `CheckResult` (erreurs en fr-FR) → évaluateur. Formule invalide : erreur `formule invalide : …`.
4. `RuntimeConfig` : valeurs composées (locals, contexte de l'écran, globaux) ; services `ICanvasHost`, `IConnectorHost`, `ITracer`.
5. Au premier niveau : `RefreshNamedFormulasAsync` (formules nommées de `App.Formulas`, dans l'ordre).
6. Écriture en échec non gérée dans une action de premier niveau : notification (`_notices`, première erreur seulement).

`owner = null` : script, sur l'écran courant.

## Propriétés d'un contrôle

`PropertyAsync(e, property, type)`, premier cas qui s'applique :

1. propriété de composant (`ComponentPropertyAsync`)
2. timer (`TimerProperty`)
3. `App.ActiveScreen`, `Screen.Name`
4. galerie (`GalleryPropertyAsync`), formulaire (`FormPropertyAsync`), `Valid` d'une carte
5. liste de choix (`Selected`, `SelectedItems`, `SelectedText`)
6. valeur saisie (`_overrides`, clé par `KeyAsync`)
7. formule de la propriété (hors comportement)
8. sortie d'un contrôle de saisie → formule de l'entrée qui l'initialise (`Inputs`)
9. vide

Le résultat passe par `Coerce` : valeur simple → texte, record et table ramenés aux colonnes du type (`Conform` : nom, sinon nom d'affichage ; champs absents vides).

## Fonctions canvas

`InvokeAsync(name, args, returnType)` : fonctions d'état et de navigation, dans `Runtime.cs` :

| Fonction | Effet |
|---|---|
| `Select` | [controls](controls.md#galeries) |
| `__Set` | écrit la variable (valeur coercée au type de la variable) |
| `SetProperty` | valeur saisie + `OnChange` ([controls](controls.md#saisie)) |
| `Reset` | contrôle ou composant |
| `SubmitForm`, `NewForm`, `EditForm`, `ViewForm`, `ResetForm` | [controls](controls.md#formulaires) |
| `Comp.Fn` | fonction de composant ([controls](controls.md#composants)) |
| `Navigate`, `Back` | `OnHidden`, historique, contexte, `OnVisible`, timers |
| `UpdateContext` | contexte de l'écran en cours |
| `Notify`, `Assert` | `Notifications`, `AssertFailures` |
| `Concurrent`, `Copy`, `Download`, `Print`, `Exit`, `SetFocus`, `RequestHide`, `Enable`, `Disable` | sans effet |

`InvokeMoreAsync` (`Runtime.Functions.cs`) :

| Fonctions | Détail |
|---|---|
| `__Track` | note les erreurs d'écriture ([tables](tables.md#erreurs-décriture)) |
| `Remove`, `RemoveIf`, `UpdateIf`, `Update`, `GroupBy`, `Ungroup` | [tables](tables.md#modifications) |
| `Relate`, `Unrelate`, `Validate`, `Defaults` | [tables](tables.md) |
| `Errors`, `Revert`, `DataSourceInfo`, `RecordInfo` | [tables](tables.md#erreurs-décriture) |
| `User`, `Param` | d'après `RunContext` |
| `Launch` | noté dans `Launches` |
| `SaveData`, `LoadData`, `ClearData` | stockage en mémoire, propre au cas |
| `Choices` | valeurs de l'option set |
| `HashTags` | `#` + lettres, chiffres, `_`, symboles monétaires (au moins une lettre ou un chiffre) |

Autre fonction canvas : erreur `non pris en charge par le runtime`. `Trace` : `ITracer.LogAsync` → `Traces`.

## FormulaRewriter

Réécrit le texte avant la liaison, par éditions sur les spans de l'arbre :

| Source | Réécriture |
|---|---|
| `Self`, `Parent` | nom du contrôle |
| `SetProperty(Ctrl.Prop, v)` | cible en texte |
| `Set(v, x)` (v global) | `__Set("v", x)` |
| `Filter(T, c1, c2…)` | `Filter(T, (c1) && (c2))` |
| `Choices(T.Col)` | `Choices(ShowColumns(T, Col))` |
| `Patch`, `Collect`, `Update`, `UpdateIf` sur une table | `__Track("T", "Patch", …)` (`UpdateIf` → `Patch`) |
| comparaison de contrôles, d'écrans, `App.ActiveScreen` | comparaison de leurs noms |

`RewriteNames` : prédicats (élément, table, variable globale) fournis par `Runtime`.

## ControlRecord

`RecordValue` d'un `Element` ; `ToObject()` = nom de l'élément (comparaison de contrôles).

## Étendre

- Fonction canvas : signature dans `CanvasLibrary`, effet dans `InvokeAsync` (état, navigation) ou `InvokeMoreAsync` (reste). Hors des deux : « non pris en charge ».
- Propriété calculée : nouveau cas dans `PropertyAsync`, avant la valeur saisie.
- Réécriture : edit dans `FormulaRewriter.Rewrite` + collecte dans `Collector`.
- Réglage d'exécution : champ de `RunContext`, rempli par `TestLoader` ou `Program`.
- État par cas : à vider dans `Reset()`.

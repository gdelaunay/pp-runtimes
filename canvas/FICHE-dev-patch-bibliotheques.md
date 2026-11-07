# Fiche de dev : Patch d'une ligne introuvable, composants de bibliothèque

Deux comportements à reporter de pp-toolkit dans le runtime canvas de pp-runtimes. Ils y sont déjà faits et testés, et le code source est consultable (`../../pp-toolkit`). Les deux dépôts restent **indépendants** : on recopie et on adapte le code, sans dépendance de l'un à l'autre.

Références pp-toolkit :
- commit `1a38e7e` : Patch et Remove (`engine/fx/RuntimeData.cs`, classe `KeyedTable`) ;
- commit `8687610` : bibliothèques (`validators/pa-formulas/model.mjs`, `core/canvas-libraries.mjs` → `libraryComponentFiles`).

Règles :
- Le dépôt a du travail en cours non commité (`Runtime.Controls.cs`, `Runtime.Galleries.cs`, `Runtime.Recalc.cs`, `Lines.cs`, `Runtime.Publish.cs`, `ScratchPerf.cs`…) : n'y touche pas, et ne le mélange pas à tes changements.
- Ne commite pas : propose le message et attends la validation. Pas de trailer `Co-Authored-By`.
- Chaque changement s'accompagne de ses cas de test (`engine/tests`, fixtures `engine/tests/fixtures/apps/…`) et d'une doc à jour (`docs/support.md`, `docs/engine/*.md`), qui décrit l'état actuel et non l'historique.

## 1. Patch d'une ligne introuvable

### Relevé dans Studio (2026-11-07, table Dataverse `Projets pp`, entité `pptst_PpProjet`)

| Cas | Résultat |
|---|---|
| `Patch(T, varA, {…})`, où `varA` est une ligne supprimée | **pas d'erreur** : la ligne est recréée **avec le même GUID** (upsert) |
| `Patch(T, {pptst_ppprojetid: GUID("…01")}, {…})`, clé inventée | pas d'erreur, ligne créée avec cette clé |
| `Patch(T, {pptst_nom: "INEXISTANT"}, {pptst_nom: "PATCH Y"})`, sans clé, aucune ligne ne correspond | pas d'erreur, ligne `PATCH Y` créée (aucune ligne `INEXISTANT`) |
| Patch sans `IfError` | pas de bannière ; `Errors(T)` reste vide dans tous les cas |
| `Remove(T, varA)` sur une ligne déjà supprimée | erreur `Kind = 7` (`NotFound`), message : `Erreur réseau lors de l'utilisation de la fonction Remove : L'enregistrement spécifié est introuvable. Réponse du serveur : [Projets pp] Entity 'pptst_PpProjet' With Id = <guid> Does Not Exist`. Absente de `Errors(T)` |
| Collection : `Patch(colT, {Id: 2; Nom: "Z"}, {Nom: "B"})`, ligne absente | pas d'erreur, ajout de `{Nom: "B"}` : **seuls les changements**, `Id` vide |
| Collection : `Patch(colT, varC, {Nom: "A2"})`, où `varC` a été retiré | pas d'erreur, ajout de `{Nom: "A2"}`, `Id` vide |

Non vérifié : si les autres champs de l'enregistrement de base sont repris dans la ligne créée. pp-toolkit fusionne les champs dans cet ordre de priorité : changements, puis champs de base, sinon vide.

### À faire

- **`SourceTable.PatchCoreAsync`** (`engine/src/Execution/Runtime.Data.cs`) : quand la ligne est introuvable, l'ajouter comme le fait déjà la branche « enregistrement de base sans clé ». Elle garde la clé de l'enregistrement si c'est un GUID, sinon une clé est générée par `AppendAsync`. pp-toolkit : condition `clé vide || IndexOf(baseRecord) < 0`. Garde le test de la clé vide **en premier** : sinon, un `Defaults(T)` pourrait retrouver une ligne existante par ses champs simples.
- **Avec un store** (`store != null`, ligne hors du cache ou requête déléguée) : aujourd'hui, `store.UpdateAsync` « la refuse si elle est introuvable ». Le store doit maintenant faire un upsert, comme Dataverse : à vérifier pour chaque implémentation de `ITableStore`, l'API Web en direct comme DataWorld. Sur Dataverse, un `PATCH entity(id)` sans `If-Match` crée la ligne. Il ne faut surtout pas ajouter `If-Match: *`.
- **`Remove` introuvable** : remplacer `"Remove : ligne introuvable"` par le message de Studio ci-dessus. Le nom affiché de la source vient de `DataSource`. Pour l'entité, Studio affiche le nom de schéma (`pptst_PpProjet`) : pp-toolkit se contente du nom logique, prends le nom de schéma s'il est dans les métadonnées. Sans clé ni source, garde la première phrase seule. Notification d'une écriture non gérée : la doc mentionne « Erreur réseau lors de l'utilisation de la fonction Patch : [Projets pp] … », vérifie que le format reste cohérent.
- **Collections** (`Runtime.Tables.cs`) : dans pp-toolkit, le moteur 1.8.1 ajoutait déjà les seuls changements. Vérifie-le ici par un cas de test : la table des collections surcharge `PatchCoreAsync`, et `Galerie.__Row` peut avoir un effet. `Update` d'une ligne introuvable ne fait rien, sans erreur : déjà en place et relevé séparément, ne pas changer.
- **Doc** : `docs/support.md` l.85 (limite « Patch sur une ligne introuvable réussit sans rien écrire (Studio : erreur) ») à retirer, à remplacer par le comportement ci-dessus (section Tables), plus `docs/engine/tables.md` (Patch, Remove).
- **Tests** à reprendre de pp-toolkit (`engine/fx/fixtures/apps/Donnees/tests/donnees.yaml`, cas « Patch d'une ligne introuvable » et « Remove d'une ligne introuvable » ; `Runtime/tests/runtime.yaml`, cas « Patch d'une ligne introuvable dans une collection ») : ligne supprimée puis recréée avec sa clé, clé inventée, enregistrement sans clé, `Errors` vide, message du `Remove`, collection. Ajoute un cas avec store si la fixture le permet.

## 2. Composants de bibliothèque

### Principe (pp-toolkit)

Une instance de composant de bibliothèque porte `ComponentLibraryUniqueName: <Lib>` dans son `.pa.yaml`. Les sources de la bibliothèque sont dans `libraries/<Lib>/Src/Components/*.pa.yaml`, à la racine du projet pp-toolkit, c'est-à-dire dans `<appDir>/../../libraries`. Leur format est le même que celui d'un composant local (`ComponentDefinitions`). pp-toolkit les charge **comme des fichiers de l'app** : le runtime les exécute alors comme des composants locaux, sans autre changement.

Aujourd'hui, ici : `docs/support.md` l.44 et 86, « composants de bibliothèque non pris en charge (instance opaque) ».

### À faire

- **`AppLoader.Load`** (`engine/src/Loading/AppLoader.cs`) : relever les `ComponentLibraryUniqueName` des fichiers de l'app, puis ajouter les `.pa.yaml` de `libraries/<Lib>/Src/Components/` à la liste `files`, **avant** les deux passes (`ComponentDefinitions`, puis `AddFile`). Une définition locale du même nom l'emporte, ou au moins ne doit pas faire planter le chargement.
- **Dossier des bibliothèques** : par défaut `<appDir>/../../libraries`, qui suit la structure d'un projet pp-toolkit. Si les points d'entrée (CLI, front, `Fixtures.cs`) le permettent simplement, ajoute un paramètre optionnel pour le remplacer. Sinon, garde la valeur par défaut seule. Bibliothèque introuvable : instance opaque, comme aujourd'hui, sans erreur.
- **Typage** : les instances deviennent typées (`TypingTests` / `LoaderTests` : vérifie qu'aucun test ne comptait sur l'opacité).
- **Hors du périmètre** : lire la copie publiée du composant dans le `.msapr` (`msapp/Components/<id>.json`, en JSON). L'exécution se base sur les sources, une modification non publiée de la bibliothèque est donc prise en compte. Note-le dans la doc.
- **Fixture** : `engine/tests/fixtures/libraries/LibTest/Src/Components/cmpEtiquette.pa.yaml`. Copie celle de pp-toolkit (`engine/fx/fixtures/libraries/LibTest`), qui teste une entrée avec `Default`, une sortie qui lit un contrôle interne et une `OutputFunction`. Ajoute deux instances `etqA` (`Libelle: ="Bonjour"`) et `etqB` (sans entrée) dans l'app de test Runtime, avec le cas « Composant de bibliothèque » : `etqA.Longueur = 9 && etqB.Longueur = 3`, `etqA.Encadrer("|") = "|Bonjour|" && etqB.Encadrer("|") = "|?|"`. La fixture `Dataverse/Src/Ecran1.pa.yaml` a déjà une instance `cmpBadge` de `pptst_pptestlib_8d04a` : vérifie qu'elle reste opaque, puisque cette bibliothèque n'existe pas dans les fixtures, ou fournis-la.
- **Doc** : `docs/support.md` (section Composants, Limites), `docs/engine/loading.md` (étape de chargement, instance de bibliothèque).

## Fin

- Tous les tests de `engine/tests` passent : `dotnet test`, dans la mesure où les tests `Live` sont exclus par défaut.
- Rapport court : ce qui a changé, ce qui a été vérifié, ce qui reste non vérifié (champs de base dans l'upsert, upsert du store en direct).
- Message de commit proposé, sans committer.

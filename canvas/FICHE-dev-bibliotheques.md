# Fiche de dev : composants de bibliothèque

Un comportement à reporter de pp-toolkit dans le runtime canvas de pp-runtimes. Il y est déjà fait et testé, et le code source est consultable (`_upstream/pp-toolkit`). Les deux dépôts restent **indépendants** : on recopie et on adapte le code, sans dépendance de l'un à l'autre.

Référence pp-toolkit : commit `8687610` (`validators/pa-formulas/model.mjs`, `core/canvas-libraries.mjs` → `libraryComponentFiles`).

Règles :
- Ne commite pas : propose le message et attends la validation. Pas de trailer `Co-Authored-By`.
- Chaque changement s'accompagne de ses cas de test (`engine/tests`, fixtures `engine/tests/fixtures/apps/…`) et d'une doc à jour (`docs/support.md`, `docs/engine/*.md`), qui décrit l'état actuel et non l'historique.

## Principe (pp-toolkit)

Une instance de composant de bibliothèque porte `ComponentLibraryUniqueName: <Lib>` dans son `.pa.yaml`. Les sources de la bibliothèque sont dans `libraries/<Lib>/Src/Components/*.pa.yaml`, à la racine du projet pp-toolkit, c'est-à-dire dans `<appDir>/../../libraries`. Leur format est le même que celui d'un composant local (`ComponentDefinitions`). pp-toolkit les charge **comme des fichiers de l'app** : le runtime les exécute alors comme des composants locaux, sans autre changement.

Aujourd'hui, ici : `docs/support.md`, « composants de bibliothèque non pris en charge (instance opaque) ».

## À faire

- **`AppLoader.Load`** (`engine/src/Loading/AppLoader.cs`) : relever les `ComponentLibraryUniqueName` des fichiers de l'app, puis ajouter les `.pa.yaml` de `libraries/<Lib>/Src/Components/` à la liste `files`, **avant** les deux passes (`ComponentDefinitions`, puis `AddFile`). Une définition locale du même nom l'emporte, ou au moins ne doit pas faire planter le chargement.
- **Dossier des bibliothèques** : par défaut `<appDir>/../../libraries`, qui suit la structure d'un projet pp-toolkit. Si les points d'entrée (CLI, front, `Fixtures.cs`) le permettent simplement, ajoute un paramètre optionnel pour le remplacer. Sinon, garde la valeur par défaut seule. Bibliothèque introuvable : instance opaque, comme aujourd'hui, sans erreur.
- **Typage** : les instances deviennent typées (`TypingTests` / `LoaderTests` : vérifie qu'aucun test ne comptait sur l'opacité).
- **Hors du périmètre** : lire la copie publiée du composant dans le `.msapr` (`msapp/Components/<id>.json`, en JSON). L'exécution se base sur les sources, une modification non publiée de la bibliothèque est donc prise en compte. Note-le dans la doc.
- **Fixture** : `engine/tests/fixtures/libraries/LibTest/Src/Components/cmpEtiquette.pa.yaml`. Copie celle de pp-toolkit (`engine/fx/fixtures/libraries/LibTest`), qui teste une entrée avec `Default`, une sortie qui lit un contrôle interne et une `OutputFunction`. Ajoute deux instances `etqA` (`Libelle: ="Bonjour"`) et `etqB` (sans entrée) dans l'app de test Runtime, avec le cas « Composant de bibliothèque » : `etqA.Longueur = 9 && etqB.Longueur = 3`, `etqA.Encadrer("|") = "|Bonjour|" && etqB.Encadrer("|") = "|?|"`. La fixture `Dataverse/Src/Ecran1.pa.yaml` a déjà une instance `cmpBadge` de `pptst_pptestlib_8d04a` : vérifie qu'elle reste opaque, puisque cette bibliothèque n'existe pas dans les fixtures, ou fournis-la.
- **Doc** : `docs/support.md` (section Composants, Limites), `docs/engine/loading.md` (étape de chargement, instance de bibliothèque).

## Fin

- Tous les tests de `engine/tests` passent : `dotnet test`, dans la mesure où les tests `Live` sont exclus par défaut.
- Rapport court : ce qui a changé, ce qui a été vérifié, ce qui reste non vérifié.
- Message de commit proposé, sans committer.

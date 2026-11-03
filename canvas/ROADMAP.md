# Roadmap du runtime canvas

État actuel : [README.md](README.md).

## Cible

Le runtime complet : le moteur actuel, rendu réactif, qui tourne comme un serveur et pousse l'état vers un front.

```
app : Src/*.pa.yaml + *.msapr (+ tests/*.yaml)
                    ↓
    ┌───────────────────────────────┐
    │     Runtime (C#)              │
    │  éléments de l'app            │
    │  + RecalcEngine               │  ← avec la config d'AppTypes
    │  + fonctions canvas           │
    │  + sources locales (TableValue)│
    │  + boucle d'événements        │
    └───────────────┬───────────────┘
                    ↓
     onUpdate → WebSocket → front (Fluent)
     clic → POST /event → Eval("Button1.OnSelect")
```

Chaque dépendance qui change déclenche `onUpdate`, et le serveur pousse `(name, value)` au front : « Excel qui recalcule une cellule ». Le chemin d'un clic est celui de `Select(...)` dans les tests. Les deux usages en découlent : une preview (runtime et front), et les tests (le même runtime, sans front, avec les étapes en entrée). Le plan du front : [frontend/README.md](frontend/README.md).

## Étapes, dans l'ordre

1. **Fonctions canvas restantes** :
   - `Validate` :
     - sémantique (doc Microsoft) : vide si la valeur est valide, sinon un message d'erreur, d'après les contraintes du `.msapr` (`Required`, `MaxLength`, `MinValue`, `MaxValue`, celles de `DataSourceInfo`) ; toujours vide sur une collection. Message propre au runtime, comme pour `Errors` ;
     - deux formes : `Validate(T, Col, valeur)`, colonne en identifiant, et `Validate(T, ligne, changements)`, record fusionné puis vérifié colonne par colonne (`Validate(T, EditRecord, Gallery.Updates)`) ;
     - difficulté : la 2e position est une colonne ou un record, et un nom seul (`EditRecord`) peut désigner l'un ou l'autre. `AlwaysIdentifier` (celui de `GroupBy`) casse la forme record. Il faut le statut `PossiblyIdentifier` : le binder lie alors l'argument dans la portée de la table, et la forme se choisit au typage selon que le nom est une colonne de `T` ou non ;
     - à vérifier avant d'écrire : ce que l'IR passe à l'exécution pour un `PossiblyIdentifier` lié à une colonne (texte du nom, ou lecture du champ dans une portée de ligne absente) ; sinon, réécrire la colonne en texte (`FormulaRewriter`) ;
     - à vérifier dans Power Apps : le message et la colonne `Required` absente des changements dans la forme record ;
   - à trancher, sans équivalent local : `Confirm`, `PDF`, `ReadNFC`, `ShowHostInfo`, fonctions `AI*`, `Dataverse.Unmask` ;
   - à vérifier dans Power Apps : `Errors` après un `Update` ou un `UpdateIf` en échec ; `Ungroup` quand une colonne du groupe existe déjà dans la table (refusé au typage par le runtime, ce qui rend inutilisable l'`Ungroup` d'une relation Dataverse).
2. **Rapport JUnit** pour la CI.
3. **Connecteurs et Dataverse en direct** : en direct pour l'intégration, simulés pour le hors ligne et la CI.
4. **Réactivité** : passer à `RecalcEngine` (`SetFormula` pour chaque propriété, callback `onUpdate`), ou suivre les dépendances soi-même, en gardant la config Studio d'`AppTypes`.
5. **Serveur** : un processus qui reste lancé (ASP.NET Core), avec un chemin d'événement (`OnSelect`, `OnChange`) et un WebSocket.
6. **Frontend** : contrôles modernes seulement, sur Fluent ([plan](frontend/README.md)).
7. **Distribution** : binaire autonome (`dotnet publish --self-contained -p:PublishSingleFile=true`), sans SDK.

## Pièges

- **Délégation OData** : sur une source simulée, `Filter(Orders, …)` ne se délègue pas comme sur Dataverse. Les sources simulées doivent respecter cette sémantique, sinon un test peut réussir à tort.
- **Rendu limité aux contrôles modernes** : les contrôles classiques ne sont pas Fluent, et une app qui en utilise se rendra mal. C'est une limite de périmètre assumée, qui borne la parité avec Power Apps. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial.

## Docs utiles

- Repo Power-Fx, `docs/overview.md` : le comportement du runtime (« *recalculates automatically* », « *always live* »), pas seulement le langage.
- Repo Power-Fx, `docs/imperative.md` : `Set`, `Collect` et `Patch` comme langage impératif sur des données en mémoire.
- pp-toolkit, `docs/tests.md` : les limites actuelles des tests côté Microsoft (pas d'exécution locale, Test Engine déprécié depuis avril 2026), que ce runtime lève.

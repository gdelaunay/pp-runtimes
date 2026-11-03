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

1. **Dataverse en direct** : en direct pour l'intégration, simulé (tables en mémoire) pour le hors ligne et la CI. Le paquet `Microsoft.PowerFx.Dataverse` est écarté : sa dernière version (1.3.2, mai 2025) est construite contre Power Fx 1.3.1 et ne se charge pas avec 1.8.1 (`DataverseDelegationParameters` : `TypeLoadException`), il dépend des internes du moteur (réservés aux assemblies signées par Microsoft) et passe par le SDK (`IOrganizationService`), pas par la Web API. Power Fx 1.8.1 fournit l'abstraction de délégation (`IDelegatableTableValue`, `DelegationParameters` et sa traduction OData, `TableDelegationInfo`), pas la réécriture des formules en requêtes : elle est à écrire, et sert aussi aux bases locales. Une source de lignes par table (`Data/ITableStore`, en mémoire aujourd'hui), sous la sémantique Dataverse du runtime : Dataverse en direct s'y branche, puis une base locale à la place de Dataverse (SQLite, SQL… : piste [database](../database/docs/database.md)). Dans l'ordre :
   1. **Lecture en direct**, sans délégation : Web API OData (`HttpClient`), lignes évaluées par le moteur, plafonnées comme dans Power Apps. Authentification par `Azure.Identity` : utilisateur d'application (secret ou certificat) pour la CI, connexion interactive en dev ; secrets hors du dépôt.
   2. **Écritures en direct** : `POST`, `PATCH`, `DELETE`, lookups par `@odata.bind`, choix en valeurs entières, erreurs du serveur dans `Errors` (les écritures de `ITableStore` n'ont pas encore de canal d'erreur).
   3. **Délégation** : réécriture de `Filter`, `LookUp`, `Sort`, `FirstN`, `CountRows` en une requête neutre, traduite en OData (puis en SQL pour une base locale). Les tables en mémoire appliquent la même sémantique : ce qui n'est pas délégable y est plafonné comme sur Dataverse.
   4. **Connecteurs** (Office 365, SharePoint…) : `Microsoft.PowerFx.Connectors` appelle les vrais services par le service de connecteurs ; mode simulé à concevoir.
2. **Réactivité** : passer à `RecalcEngine` (`SetFormula` pour chaque propriété, callback `onUpdate`), ou suivre les dépendances soi-même, en gardant la config Studio d'`AppTypes`.
3. **Serveur** : un processus qui reste lancé (ASP.NET Core), avec un chemin d'événement (`OnSelect`, `OnChange`) et un WebSocket.
4. **Frontend** : contrôles modernes seulement, sur Fluent ([plan](frontend/README.md)).
5. **Distribution** : binaire autonome, sans SDK — faite pour le CLI `pp-canvas` (`dotnet publish engine/src -c Release` : single file self-contained, voir README). À prévoir plus tard :
   - un publish à relancer après l'étape 1 (nouveaux paquets, `Azure.Identity`…) puis avec le serveur et le front embarqués (étapes 3-4) — de la config, pas du code ;
   - valider le binaire sur une machine sans .NET installé (fait ici avec le SDK présent) ;
   - autres cibles : `-r linux-x64` / `osx-arm64` au publish (CI, devs Mac/Linux) ;
   - taille (~39 Mo) : trimming désactivé (réflexion Power Fx, YamlDotNet, Publicizer), à retenter de façon ciblée pour alléger.

## À vérifier dans Power Apps

Comportements que la doc Microsoft ne tranche pas, implémentés au plus probable :

- `Validate` : le message, l'ordre des contraintes, une colonne `Required` absente des changements dans la forme record ;
- `Required` des colonnes `SystemRequired` (clé, propriétaire, état) : jamais requises par le runtime, pour `Validate` comme pour `DataSourceInfo` ;
- `Errors` après un `Update` ou un `UpdateIf` en échec ;
- `Ungroup` quand une colonne du groupe existe déjà dans la table : refusé au typage par le runtime, ce qui rend inutilisable l'`Ungroup` d'une relation Dataverse.

## Plus tard

Fonctions canvas sans équivalent local, à trancher (certaines avec le front) :

- `Confirm` : boîte de dialogue ;
- `PDF` (expérimentale) : rendu d'un écran ou d'un conteneur ;
- `ReadNFC` : capteur ;
- `ShowHostInfo` : informations de l'hôte ;
- fonctions `AI*` : modèles d'IA de Power Platform ;
- `Dataverse.Unmask` : colonnes masquées de Dataverse.

## Pièges

- **Délégation OData** : sur une source simulée, `Filter(Orders, …)` ne se délègue pas comme sur Dataverse. Les sources simulées doivent respecter cette sémantique, sinon un test peut réussir à tort (étape 1.3).
- **Rendu limité aux contrôles modernes** : les contrôles classiques ne sont pas Fluent, et une app qui en utilise se rendra mal. C'est une limite de périmètre assumée, qui borne la parité avec Power Apps. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

## Docs utiles

- Repo Power-Fx, `docs/overview.md` : le comportement du runtime (« *recalculates automatically* », « *always live* »), pas seulement le langage.
- Repo Power-Fx, `docs/imperative.md` : `Set`, `Collect` et `Patch` comme langage impératif sur des données en mémoire.
- pp-toolkit, `docs/tests.md` : les limites actuelles des tests côté Microsoft (pas d'exécution locale, Test Engine déprécié depuis avril 2026), que ce runtime lève.

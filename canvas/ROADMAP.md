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

1. **Autres connecteurs tabulaires** (SQL Server, Excel) : comme SharePoint, une source de lignes (`Data/ITableStore`) d'après le schéma et les capacités du `.msapr`, sa sémantique relevée en direct, et son pendant simulé ; colonnes tableau et recherches de SharePoint. Puis une base locale à la place de Dataverse (SQLite, SQL… : piste [database](../database/docs/database.md)).
2. **Réactivité** : passer à `RecalcEngine` (`SetFormula` pour chaque propriété, callback `onUpdate`), ou suivre les dépendances soi-même, en gardant la config Studio d'`AppTypes`.
3. **Serveur** : un processus qui reste lancé (ASP.NET Core), avec un chemin d'événement (`OnSelect`, `OnChange`) et un WebSocket.
4. **Frontend** : contrôles modernes seulement, sur Fluent ([plan](frontend/README.md)).
5. **Distribution** : binaire autonome (`dotnet publish --self-contained -p:PublishSingleFile=true`), sans SDK.

Tables Dataverse et connecteurs sont lus et appelés par le runtime lui-même, sans les paquets Power Fx prévus pour : `Microsoft.PowerFx.Dataverse` (dernière version 1.3.2, mai 2025) est construit contre Power Fx 1.3.1 et ne se charge pas avec 1.8.1 (`DataverseDelegationParameters` : `TypeLoadException`), dépend des internes du moteur et passe par le SDK, pas par la Web API ; `Microsoft.PowerFx.Connectors` part de la description OpenAPI d'un connecteur, alors que l'app ne porte que sa WADL (celle de Studio). Power Fx 1.8.1 fournit l'abstraction de délégation (`IDelegatableTableValue`, `DelegationParameters`), pas la réécriture des formules en requêtes : elle est écrite dans le runtime (`Runtime.Delegation`), et servira aussi aux autres sources.

## À vérifier dans Power Apps

Comportements que la doc Microsoft ne tranche pas, implémentés au plus probable :

- `Validate` : le message, l'ordre des contraintes, une colonne `Required` absente des changements dans la forme record ;
- `Required` des colonnes `SystemRequired` (clé, propriétaire, état) : jamais requises par le runtime, pour `Validate` comme pour `DataSourceInfo` ;
- `Errors` après un `Update` ou un `UpdateIf` en échec ;
- agrégats délégués sans aucune valeur (`Sum`, `Min`, `Max` vides, `Average` en division par zéro, comme le moteur ; Dataverse renvoie 0) et `Average` d'une colonne entière (exacte ; Dataverse la tronque) ;
- SharePoint : délégation de `IsBlank` (non délégué par le runtime, alors que la source sait filtrer sur `eq null`) et de `FirstN` ;
- connecteurs : valeur d'une opération sans réponse (`true` dans le runtime), type d'erreur d'un appel refusé (`ErrorKind.Network`), image d'une réponse (texte en data URI) ;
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

- **Délégation** : une source simulée doit sélectionner les mêmes lignes que la vraie, sinon un test peut réussir à tort. La sémantique de chaque source (casse, accents, colonnes vides, tri) est relevée en direct, par `DataverseTests` et `SharePointTests`, à étendre avec chaque nouvelle fonction déléguée.
- **Réponses simulées** : vérifiées d'après les types de la WADL, pas d'après le comportement du service (champs remplis, erreurs) : un test en direct (`--env`) reste la référence.
- **Rendu limité aux contrôles modernes** : les contrôles classiques ne sont pas Fluent, et une app qui en utilise se rendra mal. C'est une limite de périmètre assumée, qui borne la parité avec Power Apps. Le vrai travail reste la sémantique runtime (focus, sélection, navigation), pas les composants.

## Et autour (prospectif)

*Exploration, pas une position. Les questions de licence Microsoft changent et demandent de lire la doc officielle (`pa-cli/src/pa_cli/licensing.py` en référence).*

Un runtime local lèverait une limite du modèle hébergé : faire tourner des apps **hors cloud Microsoft** (CI, réseaux isolés, edge, usines sans connexion), sans licence Power Apps par utilisateur, puisque rien ne tourne sur leur plateforme. Le moteur Power Fx est sous licence MIT : l'utiliser dans un exécutable local est un droit écrit, pas une tolérance. Ce qui reste **propriétaire et hors de portée** : les connecteurs, le rendu des contrôles, l'éditeur Maker et le service managé (play links, gateway).

Brancher Dataverse en direct (Application User, Web API) en dehors de Power Apps entraîne une facturation à la capacité (stockage, appels) côté client. On éviterait alors la licence Premium par utilisateur, **seulement si** la licence Microsoft ne l'exige pas pour un client sur mesure. C'est le point à trancher en lisant vraiment les conditions avant tout argument commercial : [multiplexing](https://download.microsoft.com/download/3/D/4/3D42BDC2-6725-4B29-B75A-A5B04179958B/Licensing_Brief_PLT_Multiplexing.pdf), [licences Power Apps](https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq), [utilisateur d'application](https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app) (sans licence payante, d'après la doc), [limites d'API](https://learn.microsoft.com/power-platform/admin/api-request-limits-allocations).

## Docs utiles

- Repo Power-Fx, `docs/overview.md` : le comportement du runtime (« *recalculates automatically* », « *always live* »), pas seulement le langage.
- Repo Power-Fx, `docs/imperative.md` : `Set`, `Collect` et `Patch` comme langage impératif sur des données en mémoire.
- pp-toolkit, `docs/tests.md` : les limites actuelles des tests côté Microsoft (pas d'exécution locale, Test Engine déprécié depuis avril 2026), que ce runtime lève.

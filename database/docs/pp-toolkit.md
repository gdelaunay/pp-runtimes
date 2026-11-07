# Fiche de dev : pp-toolkit contre DataWorld

Ce qu'il faut changer dans pp-toolkit pour que `pp data` vise DataWorld sans contournement. Vérifié avec pp-toolkit (copie de `_upstream`) : plan, push, push destructif, pull, query fonctionnent dès que le point 1 est contourné. [Retour](database.md)

## 1. Pas de jeton pour une adresse locale (bloquant)

**Constat** : `connect` (`core/dataverse.mjs`) appelle `azToken(project.envUrl)` (`core/auth.mjs`), soit `az account get-access-token --resource http://localhost:5555`, avant toute requête. Azure AD ne connaît pas cette ressource : toutes les commandes `pp data` échouent avant de joindre DataWorld (qui ne vérifie aucun jeton).

**À faire** : dans `connect`, si l'hôte de `envUrl` est local (`localhost`, `127.0.0.1`, `::1`), ne pas demander de jeton ni envoyer `Authorization`. Même règle que le runtime canvas (`Data/Dataverse.cs` : `url.IsLoopback`).

```js
const local = ['localhost', '127.0.0.1', '[::1]'].includes(new URL(project.envUrl).hostname);
const token = local ? undefined : await azToken(project.envUrl, project.tenant);
// headers : Authorization seulement si token
```

**Test** : `pp.config.json` avec `"environments": { "dev": "http://localhost:5555" }`, DataWorld lancé (`dataworld serve <app.msapr>`), puis `pp data`, `pp data push`, `pp data pull <table>`.

## 2. Lien de page suivante absolu en `http` (robustesse)

**Constat** : `request` (`core/dataverse.mjs`) traite un chemin comme une URL complète seulement s'il commence par `https://` ; sinon il le préfixe par `base`. DataWorld renvoie un `@odata.nextLink` relatif à la racine du service, qui fonctionne. Un lien absolu en `http://` (autre service local, ou DataWorld s'il change) serait cassé.

**À faire** : tester `/^https?:\/\//` au lieu de `startsWith('https://')`.

## 3. Lookup vers une table inconnue de l'environnement (pull)

**Constat** : `readRecords` (`core/data-pull.mjs`) charge les métadonnées de la table visée par chaque lookup (`tables.load(column.target)`) et lit `target.columns` sans vérifier qu'elle existe. Contre DataWorld, une table visée mais absente des `.msapr` (`account` pour `pptst_client`) donne `Cannot read properties of undefined (reading 'columns')`. Contournement actuel : `--columns`.

**À faire** : table visée introuvable → colonne écartée avec un avertissement (ou erreur claire nommant la colonne et la table).

## Hors de cette fiche

- `pp tables push` vers DataWorld : demande des écritures de métadonnées côté DataWorld (piste lointaine, [database](database.md#pistes)).
- Comportements propres à DataWorld, déjà gérés de son côté : solutions (toute solution demandée existe, préfixe déduit), `Keys` vides, `SchemaName` déduit ([api](api.md#plateforme)).

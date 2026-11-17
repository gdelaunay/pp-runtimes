# Écrire les tests d'une app

Les tests sont ceux de **Test Studio** (suites, cas, étapes en Power Fx), joués localement. [Retour](README.md)

## Structure

Une app = un dossier `Src/*.pa.yaml` (sources de Studio), avec en option son `*.msapr` (sources de données, connecteurs) et un dossier `tests/` :

| Fichier | Contenu |
|---|---|
| `tests/*.yaml` | une suite par fichier |
| `tests/_app.yaml` | propriétés globales : `OnTestCaseStart`, `OnTestCaseComplete`, `OnTestSuiteComplete` |
| `tests/_runtime.yaml` | exécution locale : `User` (`FullName`, `Email`, `Image`, `EntraObjectId`), `Params` (valeurs de `Param(nom)`) |
| `tests/data/*.yaml`, `*.csv` | lignes des tables au début de chaque cas ; sans fichier, tables vides |
| `tests/connectors/*.yaml` | réponses simulées des connecteurs ; sans fichier, tout appel est en erreur |

Les fichiers commençant par `_` dans `data/` et `connectors/` sont ignorés.

Une app d'un projet pp-toolkit a ses composants de bibliothèque dans `<app>/../../libraries/<Lib>/Src/Components/*.pa.yaml`, lus comme des composants locaux ; autre emplacement : `--libraries <dossier>`. Bibliothèque introuvable : ses instances ne sont pas typées ([support](support.md#composants)).

## Suites et cas

```yaml
Suite: Projets
Description: …          # facultatif
Id: projets             # facultatif, à défaut le nom
Cases:
  - Name: Création
    Steps:
      - Select(btnNouveau)
      - Description: Saisie du nom
        Formula: SetProperty(txtNom.Text, "Alpha")
      - Assert(lblTitre.Text = "Alpha", "Titre attendu")
```

- Étape : formule seule, ou `{ Description, Formula }`. Une formule contenant `:` se met entre guillemets ou en bloc `|-`.
- Chaque cas part d'une app neuve : `OnStart`, écran de départ, variables et collections vides, tables rechargées, aucune saisie, horloge à 0.
- Un cas s'arrête à la première erreur ou au premier `Assert` faux. Un cas sans étape est ignoré.
- `OnTestCaseComplete` voit `TestCaseResult`, `OnTestSuiteComplete` voit `TestSuiteResult` (champs de la doc Microsoft). Une erreur de `OnTestCaseComplete` fait échouer le cas, celle de `OnTestSuiteComplete` est signalée sur la suite.

## Données de test

Un fichier par table (YAML ou CSV), pour les tables Dataverse et celles des connecteurs tabulaires (SharePoint, SQL Server, Excel).

```yaml
# tests/data/projets.yaml
Table: Projets pp        # facultatif, à défaut le nom du fichier
Records:
  - Id: 7c1d…            # facultatif : clé primaire, générée sinon
    pptst_nom: Alpha
    pptst_statut: En cours
    pptst_client: Contoso   # lookup : GUID, nom principal ou { colonne: valeur }
```

- **Table** : nom dans l'app, nom logique ou jeu d'entités.
- **Colonne** : nom dans les formules, nom logique, nom d'affichage, ou nom logique sans préfixe d'éditeur (`Code` → `pptst_code`).
- **Valeurs** : choix par libellé ou valeur (Oui/Non : aussi `true` / `false`) ; choix multiple en liste (CSV : `A;C`) ; date-heure sans fuseau telle quelle.
- **Lookup** : la ligne visée doit être dans les données de test.
- **Liste SharePoint** : colonnes par nom interne (`field_2`) ou d'affichage ; clé `ID` (nombre ; à défaut, numéro suivant le plus grand) ; colonne record (choix, personne) par sa valeur (`cr96f_moteur: Diesel`, champ `Value`) ou `{ champ: valeur }`.
- **CSV** : séparateur `,` ou `;` (détecté), UTF-8 ; cellule vide : colonne absente ; `null` : vide.
- Colonnes image, fichier et non typées : non prises en charge.
- Toutes les erreurs de données sont levées avant l'exécution, avec fichier et ligne.

## Réponses simulées des connecteurs

Un fichier par connecteur, vérifié d'après sa description dans le `.msapr` (opérations, paramètres, types des réponses). Chaque opération a un cas ou une liste de cas : le premier dont `Args` correspond aux arguments passés (sans `Args` : tout appel) donne sa réponse (`Response`, absente : réponse vide) ou une erreur (`Error`). Un appel sans cas est en erreur, avec ses arguments.

```yaml
# tests/connectors/Office365Users.yaml
Connector: office365users          # nom dans l'app, ou de l'API ; défaut : nom du fichier
Operations:
  MyProfileV2:
    Response: { displayName: Alice Martin, mail: alice@contoso.com }
  UserProfileV2:
    - Args: { id: bob@contoso.com }
      Response: { displayName: Bob Durand }
    - Error: Utilisateur introuvable
```

## Exécution

```
dotnet run --project engine/src -- test <dossier de l'app> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>]
```

| Option | Effet |
|---|---|
| `--junit <fichier>` | écrit un rapport JUnit |
| `--env <url>` | mode direct complet (ci-dessous) |
| `--dataverse <url>` | tables Dataverse seules lues et écrites à cette adresse (environnement, ou Dataworld en local) ; tables tabulaires en mémoire, connecteurs simulés |
| `--libraries <dossier>` | bibliothèques de composants lues dans ce dossier, au lieu de `<dossier de l'app>/../../libraries` |

Code de sortie : 0 tout réussi ; 1 un cas échoue ; 2 l'app ou ses tests ne se chargent pas (YAML invalide, données de test ou réponses simulées qui ne correspondent pas à l'app : fichier et ligne ou opération indiqués), ou rapport JUnit non écrit.

Messages en français ou en anglais : `PP_LANG` (`fr`, `en`), sinon la langue du système.

### Mode direct (`--env https://<org>.crm.dynamics.com`)

> **Ouvrir une app, c'est exécuter son code avec vos droits.** En mode direct (`--env`, `--dataverse`), toute app ouverte par le processus — y compris un `.msapp` glissé sur la page de `dev` — lit et écrit dans l'environnement dès son `OnStart`, sans le consentement que demande Power Apps. N'y ouvrir que des apps de confiance ; la commande l'annonce au démarrage (« mode direct : écritures réelles sur … »).

- Tables Dataverse de l'app lues dans l'environnement (Web API) ; tables des connecteurs tabulaires par le service de connecteurs, avec la connexion de l'app (référence du `.msapr`) si elle est active, sinon la première active de l'API. Au lieu des données de test, à chaque cas (la limite de lignes de données de l'app au plus sans délégation).
- Écritures faites dans la source (`Patch`, `Collect`, `Remove`, `Relate`…). Les données ne sont **pas** remises à zéro entre les cas : les tests créent leurs propres lignes et les suppriment.
- Écriture refusée : erreur `ErrorKind.Sync` avec le message du serveur, dans `Errors`.
- Connecteurs appelés au lieu des réponses simulées, avec une connexion active de l'environnement, comme Power Apps.
- Authentification : session `az` en dev ; en CI, utilisateur d'application (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`, comme `DefaultAzureCredential`).

### Rapport JUnit

Une suite Test Studio par `<testsuite>`, un cas par `<testcase>` (`classname` : la suite, `time` : durée), `<failure>` (étape et message), `<skipped>` (cas ignoré). Traces (`Trace`), notifications (`Notify`) et `Launch` du cas dans `<system-out>`. Échec de `OnTestSuiteComplete` : cas `OnTestSuiteComplete` en `<error>`. Dossier du fichier créé au besoin ; pas de rapport si l'app ne se charge pas.

# Audit avant publication — pp-runtimes

Audit du 15 novembre 2026, commit `51c35a6`. Passe large sur les deux briques ; la fidélité à Power Apps et à Dataverse n'a pas été évaluée.

## Résumé

- Tout compile, 669 tests passent, aucune dépendance vulnérable en production, la doc technique est exacte dans l'ensemble.
- **Trois bloquants**, rapides à lever : DataWorld accepte les requêtes d'une page web tierce (S1), les fixtures exposent un tenant réel (S2), pas de `LICENSE` (B1).
- Les choix sont notés sous chaque item (« Décision »). Restent à trancher à la fin : A1, et l'audit juridique (B1, L2).
- Le runtime canvas est correctement fermé : boucle locale seule, hôte et origine filtrés, aucune traversée de chemin.
- Aucune écriture vers un environnement réel sans `--env`, `--dataverse` ou une variable `PP_CANVAS_*`.
- Les défauts de correction sont des cas d'erreur mal traités, pas des résultats faux.
- La livraison n'est pas prête : README racine, quickstart, version, CI.
- Non exécuté : clone neuf, build Linux ou macOS, tests en direct, binaire sur une machine sans .NET.

---

## 1. Sécurité

- **[Bloquant] S1 — DataWorld : aucun filtre d'hôte ni d'origine**
  - Où : `database/src/Server.cs:10`, `database/src/Api/WebApi.cs:28-36`
  - Problème : le service répond quel que soit `Host` ou `Origin`, et lit le corps JSON sans regarder `Content-Type`.
  - Scénario : DataWorld tourne, l'utilisateur visite une page quelconque. Par DNS rebinding, la page lit, modifie et supprime toute la base. Sans rebinding, un `POST` en `text/plain` crée déjà des lignes. Vérifié : `Host: evil.example` → 200 ; `POST` avec `Origin: https://evil.example` → ligne créée.
  - Correction : reprendre le middleware `Allowed` de `canvas/engine/src/Hosting/DevServer.cs:71-77`.
  - Effort : S

- **[Bloquant] S2 — Identifiants d'un tenant réel dans les fichiers suivis**
  - Où : `canvas/engine/tests/fixtures/apps/{Dataverse,Donnees,N2N,SharePoint,Tabulaire}/*.msapr`, `database/tests/fixtures/*.msapr`, `.releves/studio.md:7`, `canvas/engine/tests/fixtures/apps/Tabulaire/tests/data/Voitures.yaml:8-9`
  - Problème : on y trouve `dev-gd.crm12.dynamics.com`, `sydappsdata.sharepoint.com/sites/SharepointSandbox-Goulwen`, `tests-gd-server.database.windows.net`, un identifiant de connexion Excel et deux adresses `@sydappsdata.onmicrosoft.com`. Aucun jeton ni mot de passe.
  - Scénario : à la publication, ces noms deviennent publics pour toujours, historique Git compris (254 commits).
  - Correction : décider avant le premier push public. Soit neutraliser les fixtures et publier un historique réécrit ou neuf, soit accepter avec l'accord du propriétaire du tenant. Sortir `.releves/` du dépôt dans le même geste (consignes d'agent IA, sans intérêt pour un tiers).
  - Effort : M
  - Décision : données sans gravité, acceptées par le propriétaire du tenant. Nettoyer les fixtures comme dans pp-toolkit (commit `49ce05a`) et passer `.releves/` en `.gitignore` ; pas de réécriture de l'historique, sauf découverte d'un élément sensible (jeton ou autre).

- **[Important] S3 — Canvas : en mode direct, toute app ouverte agit avec les droits de l'utilisateur, sans avertissement**
  - Où : `canvas/engine/src/Apps.cs:39-53`, `canvas/engine/src/Hosting/AppRegistry.cs:46`
  - Problème : `--env` vaut pour toute app ouverte par le processus, y compris un `.msapp` glissé sur la page. Les formules s'exécutent dès `OnStart` avec les jetons Dataverse et API Hub.
  - Scénario : `pp-canvas dev --env https://prod…` reste lancé ; l'utilisateur ouvre un `.msapp` reçu d'un tiers ; son `OnStart` supprime des lignes ou envoie un courriel. Power Apps demande un consentement, pas ce runtime.
  - Correction : comportement voulu ; l'écrire en tête de `canvas/docs/tests.md` et afficher au démarrage « mode direct : écritures réelles sur <url> ».
  - Effort : S

- **[Important] S4 — Canvas : l'origine `localhost:5173` est admise en permanence**
  - Où : `canvas/engine/src/Hosting/DevServer.cs:76`
  - Problème : le port du Vite de développement est accepté même par le binaire publié.
  - Scénario : l'utilisateur fait tourner un autre projet web sur 5173. Ses scripts, dépendances tierces comprises, peuvent lister les dossiers du disque, ouvrir des apps et piloter une session.
  - Correction : n'admettre 5173 que sur option, passée par `dev.mjs`.
  - Effort : S

## 2. Correction et robustesse

- **[Important] C2 — Canvas : les pannes internes sont déguisées en erreurs de formule (4 occurrences)**
  - Où : `canvas/engine/src/Execution/Runtime.cs:240`, `canvas/engine/src/Typing/AppTypes.cs:156`, `:200`, `:364`
  - Problème : `catch (Exception)` transforme toute exception du moteur en `ErrorValue`, ou l'ignore au typage.
  - Scénario : un bug du moteur pendant le calcul d'une propriété donne une valeur vide à l'écran ; dans un test, un `IfError` de l'app l'avale et le cas passe. Rien dans le journal.
  - Correction : ne convertir que `RejectedException` et les erreurs attendues ; journaliser les autres et faire échouer la suite de tests.
  - Effort : M

- **[Important] C3 — DataWorld : exceptions non gérées, réponse 500 sans corps d'erreur**
  - Où : `database/src/Api/WebApi.cs:30-58`
  - Problème : seule `ODataException` est traduite, et l'objet JSON attendu est vérifié hors du `try` qui la traduit.
  - Scénario : `$filter=createdon gt 2024-13-45T99:99` → 500 ; corps `[1]` → 500. Vérifié.
  - Correction : un seul `try` autour de la lecture du corps et de `Handle`, qui rend toujours le format d'erreur de Dataverse.
  - Effort : S

- **[Important] C4 — Canvas : limite de dépôt de 64 Mo jamais atteinte, Kestrel coupe à 30 Mo**
  - Où : `canvas/engine/src/Loading/Staging.cs:13`, `canvas/engine/src/Hosting/DevServer.cs:131-157`
  - Problème : `MaxRequestBodySize` n'est pas réglé.
  - Scénario : un `.msapp` de 40 Mo → 400 avec un message anglais de Kestrel ; un fichier de 40 Mo dans `Attachments` → 413 et une exception non gérée en console. Vérifié.
  - Correction : régler la limite Kestrel sur `Staging.MaxBytes`, ou ramener la constante et la doc à 30 Mo.
  - Effort : S
  - Décision : Kestrel à 64 Mo (`Staging.MaxBytes`), pour l'instant.

## 3. Architecture

Dette à connaître, sans urgence :

- **A1 — `Runtime` fait 4 614 lignes en 17 fichiers partiels** (`canvas/engine/src/Execution/Runtime*.cs`). Tout l'état privé est partagé, dont les drapeaux `_fresh`, `_overflow`, `_settling`, `_acting`, `_depth`. Si un découpage se fait un jour, commencer par le cache réactif (`Recalc`, `Publish`). Les trois « gros fichiers » du prompt ne posent pas de problème.
  - Décision : à trancher à la fin.
- **A2 — Types de colonne et de contrôle portés par des chaînes** : 30 comparaisons `Type == "Lookup"` et semblables, 15 sur `Control` (exemple : `canvas/engine/src/Data/DataverseStore.cs:205-223`). Un type oublié quelque part est ignoré en silence ; un `enum` avec des `switch` exhaustifs réglerait le problème.
  - Décision : accepté, à faire maintenant.

## 4. Performance

- **[Important] P1 — Canvas : chaque session retype toute l'app**
  - Où : `canvas/engine/src/Hosting/DevSession.cs:35`, `canvas/engine/src/Execution/Runtime.cs:98`
  - Problème : chaque WebSocket crée un `Runtime`, donc un `AppTypes` complet ; rien n'est partagé entre onglets ni entre reconnexions.
  - Mesure : fixture `SharePoint` (90 éléments), à chaud : 0,9 s avant le premier lot, dont 0,57 s de démarrage (1 724 évaluations) et le reste en typage. Fixture `Releves` (43 éléments) : 0,11 s.
  - Correction : mesurer sur une vraie app ; si le coût se confirme, typer une fois par app dans `AppRegistry`.
  - Effort : M
  - Décision : refusé / facultatif (runtime de dev).

- **[Important] P2 — DataWorld : chaque écriture parcourt toute la table**
  - Où : `database/src/Api/Writes.cs:231-236`, `database/src/OData/Query.cs:150-171`
  - Problème : `SELECT max(versionnumber)` sans index à chaque écriture ; en lecture, une requête par ligne et par lookup pour les valeurs mises en forme. Non mesuré.
  - Correction : compteur de version en mémoire ou index ; jointure ou cache pour les libellés.
  - Effort : S
  - Décision : compteur de version en mémoire, initialisé au démarrage (le verrou global le protège déjà) ; libellés de lookup en cache le temps d'une requête.

- **[Important] P3 — Canvas : premier lancement du binaire en 22 s**
  - Où : `canvas/engine/src/PpCanvas.csproj:20-27`
  - Mesure : `pp-canvas.exe` fait 52,9 Mo (publication en 57 s). Premier `test` : 22,1 s ; le suivant : 1,8 s. Cause probable : analyse antivirus d'un exécutable inconnu, ajoutée à la décompression.
  - Correction : comparer avec `EnableCompressionInSingleFile=false` ; signer le binaire si une diffusion Windows est visée.
  - Effort : S pour la mesure
  - Décision : refusé / facultatif.

## 5. Build et release

- **[Bloquant] B1 — Pas de `LICENSE`.** À trancher dans l'audit juridique ; ajouter aussi la mention de non-affiliation à Microsoft prévue dans `canvas/ROADMAP.md`.
  - Décision : pas de licence pour l'instant ; à trancher plus tard, avec l'audit juridique (L2).
- **B2 — Le quickstart ne donne pas de page sur un clone neuf** (`canvas/README.md:23-29`). `dist/` n'est pas dans Git : il faut `npm install && npm run build` dans `canvas/frontend/react` avant `dotnet run`. `canvas/publish.mjs:22` lance `npm run build` sans installer les dépendances, donc échoue probablement sur un clone neuf.
- **B3 — Pas de version** : aucun `<Version>` dans les deux `.csproj`, pas d'option `--version`.
  - Décision : version `0.1.0` à ce jour.
- **B4 — CI proposée** : un workflow sur `windows-latest` et `ubuntu-latest` avec `dotnet test` des deux solutions et `npm ci && npm test && npm run build`. Ajouter une tâche qui lance DataWorld sur ses fixtures puis `PP_CANVAS_ENV=http://localhost:5555 dotnet test canvas/engine/tests --filter DataverseTests` : aucun secret, et c'est le seul filet de cohérence entre les deux briques. Sur étiquette : `publish.mjs` pour `win-x64`, `linux-x64`, `osx-arm64`.
  - Décision : proposition retenue, à faire plus tard.

## 6. Dépendances

- **L1 — Internes de Power Fx 1.8.1** (`canvas/engine/src/PpCanvas.csproj:32-41`) : 26 types ouverts par `Krafs.Publicizer`, `CS0618` désactivé pour tout le projet. 1.8.1 est la dernière version stable. Risque accepté ; une tâche de CI qui essaie chaque nouvelle version mesurerait l'écart au fil de l'eau.
  - Décision : accepté, à faire plus tard.
- **L2 — Contenus tiers à soumettre à l'audit juridique** : `canvas/reference/controls.json` (extrait de Studio), `canvas/reference/icons-rendered.json` et `canvas/frontend/react/src/classic-icons.json` (tracés des 180 icônes relevés au player), fixtures `.msapr` et `.msapp`.
  - Décision : audit juridique à faire plus tard. Référence : l'audit d'anonymisation et de conformité légale de pp-toolkit, commits `3e36cc0` à `49ce05a` (14 novembre 2026) — `3e36cc0` licences tierces et non-affiliation, `378a951` fiches de connecteurs non versionnées, `49ce05a` environnement de test anonymisé et descriptions Microsoft retirées du catalogue.

## 7. Tests

- **T1 — Le filtre d'hôte et d'origine n'a aucun test** (`canvas/engine/src/Hosting/DevServer.cs:71-77`). Trois cas avec `TestHost` suffisent ; les mêmes pour DataWorld après S1.
- **T2 — La CLI n'est pas testée** (`canvas/engine/src/Program.cs`) : codes de sortie et options.
- Les cas d'erreur de C3 ne sont pas couverts.

## 8. Documentation

- **D1 — README racine** (7 lignes) : il présente surtout `_upstream/`. Il manque l'objet du projet, les deux briques, les prérequis, trois commandes, la licence.
- **D2 — Quatre passages faux ou périmés** :
  - `canvas/README.md:137` annonce six contrôles classiques rendus ; `frontend/react/src/render.tsx:45-80` en enregistre une trentaine, galeries, formulaires et DataTable compris.
  - `canvas/README.md:23` dit Node.js facultatif (voir B2).
  - `canvas/docs/engine/hosting.md:28` et `:34` annoncent 64 Mo (voir C4).
  - `canvas/docs/engine.md` dit « toute autre exception est une panne » (voir C2).

---

## Pour assumer le projet

1. **Le moteur ne s'appuie pas sur le recalcul de Power Fx.** La réactivité est écrite à la main (`Runtime.Recalc.cs`) : cellules, atomes, invalidation. Une dépendance oubliée donne une valeur périmée à l'écran, sans erreur. Le filet est `Verify`, qui recalcule tout sans cache et liste les écarts : à garder dans les tests.
2. **Le typage est une inférence globale.** Studio ne déclare aucun type ; `AppTypes` les déduit de toutes les formules, tests compris. Une formule de test peut donc changer le type d'une variable de l'app.
3. **Les internes de Power Fx sont le socle.** Sans `Krafs.Publicizer`, 264 erreurs de compilation (chiffre de la doc, non remesuré). La version 1.8.1 est figée par nécessité.
4. **Ouvrir une app, c'est exécuter son code.** En mémoire, c'est sans risque. Avec `--env`, l'app agit comme l'utilisateur (S3). Le moteur télécharge aussi toute image dont une formule donne l'URL (`Hosting/ImageDownload.cs`).
5. **La sécurité du runtime de dev tient en sept lignes** (`DevServer.Allowed`). Une requête sans `Origin` est acceptée : c'est voulu pour `curl`, et sans danger tant qu'aucun `GET` ne modifie rien. Toute nouvelle route `GET` à effet de bord ouvrirait une faille.
6. **Une session vit le temps d'un WebSocket.** Reconnexion ou rechargement : nouvel état, `OnStart` rejoué. En direct, cela rejoue aussi ses écritures.
7. **Un `Runtime` n'est pas thread-safe**, et certaines lectures sont bloquantes (`DataverseStore.Read`, `ControlRecord`) parce que Power Fx impose des interfaces synchrones. Ne jamais appeler un runtime depuis deux fils.
8. **DataWorld est un service de dev.** Un verrou global, un utilisateur fixe, aucune sécurité, décimaux stockés en `REAL`. Le fichier `dataworld.db` est créé dans le dossier courant si `--db` est omis.
9. **Les tests en direct écrivent dans l'environnement visé** et ne remettent rien à zéro. Ne définir `PP_CANVAS_ENV` que vers un bac à sable ou DataWorld.
10. **Le catalogue des contrôles vient de pp-toolkit** (`canvas/reference/`). Une propriété manquante se corrige là-bas ; les deux projets sont indépendants mais ce fichier les lie.

## Plan d'action

**Avant toute publication**

1. S1 et T1 : filtre d'hôte et d'origine dans DataWorld, testé sur les deux serveurs. (S)
2. S2 : fixtures nettoyées comme dans pp-toolkit, `.releves/` en `.gitignore`, historique conservé. (M)
3. B1 et L2 : licence et non-affiliation, après l'audit juridique — plus tard. (S)
4. D1, B2, D2 : README racine, quickstart complet, quatre corrections de doc. (S)

**Juste après, en un lot « robustesse »**

5. T2 : tests de la CLI. (S)
6. C3 et C4 : erreurs 500 de DataWorld, limite Kestrel à 64 Mo. (S)
7. S3 et S4 : avertissement du mode direct, origine 5173 sur option. (S)
8. B3 : version `0.1.0` et `--version`. (S)

**Ensuite**

9. C2 : distinguer panne et erreur de formule. (M)
10. P2 : compteur de version en mémoire, cache des libellés. (S)
11. A2 : `enum` des types de colonne et de contrôle. (M)

**Plus tard**

12. B4, L1 : CI avec la tâche DataWorld, tâche sur les versions de Power Fx. (M)
13. A1 : à trancher. P1 et P3 : refusés / facultatifs.

## Mineurs

- Canvas : `/media` et `/blob` servent SVG et types fournis par le client sans `nosniff` ni CSP (`Hosting/DevServer.cs:47-58`).
- Canvas : `window.open(href, '_blank')` sans `noopener` (`frontend/react/src/views/classic/index.tsx:123`).
- Canvas : `@odata.nextLink` suivi tel quel avec le jeton API Hub (`Data/TabularStore.cs:60`).
- Canvas : URL d'image externe journalisée entière, paramètres de signature compris (`Hosting/ImageDownload.cs:19`).
- Canvas : message JSON invalide sur le WebSocket → exception non gérée (`Hosting/DevSession.cs:43`).
- Canvas : réponse d'erreur non JSON lue avant le statut → message illisible (`Data/DataverseStore.cs:34`, `:144`).
- Canvas : `Program.cs:64` ne capture ni `JsonException` ni `KeyNotFoundException` → trace de pile au lieu d'un message.
- Canvas : chemin absent → message système en anglais.
- Canvas : `.msapp` extrait d'un zip d'export sans limite de taille décompressée (`Loading/AppLoader.cs:109-110`).
- Canvas : `%TEMP%/pp-canvas-msapp/` jamais purgé ; fichiers déposés gardés en mémoire sans plafond (`Hosting/Blobs.cs`).
- Canvas : `_token` de `TokenHandler` lu et écrit sans verrou (`Data/TokenHandler.cs:25`).
- Canvas : `icons-rendered.json` (222 Ko) embarqué dans l'assembly sans être lu par le moteur (`PpCanvas.csproj:52`).
- DataWorld : littéral décimal tronqué face à une colonne entière (`Storage/Values.cs:91`).
- DataWorld : une colonne dont le type change dans un `.msapr` garde son ancien type SQLite (`Storage/Database.cs:86-87`).
- Racine : `AGENTS.md` et `PP-R_Demo.msapp` dans `.gitignore` sans objet pour un tiers ; ni `.editorconfig` ni `global.json`.
- Racine : l'historique Git porte deux adresses personnelles d'auteur.
- Front : 9 vulnérabilités modérées en dépendances de dev (`npm audit fix`).

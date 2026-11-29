# Documentation du runtime canvas

Le moteur (chargement, typage, évaluation, Test Studio) vit dans la lib [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas) : sa documentation est dans [son dépôt](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/). Ce qui suit documente l'hôte : la CLI, le serveur de dev, les données réseau, et le front.

| Page | Pour |
|---|---|
| [hosting](hosting.md) | comprendre et modifier le runtime de dev (HTTP, WebSocket, front servi) |
| [protocol](protocol.md) | messages entre le runtime de dev et un front : champs, clés, valeurs JSON |
| [frontend](frontend.md) | comprendre et modifier le front (un fichier par module dans `frontend/`) |
| [data](data.md) | les sources que l'hôte branche : Dataverse, connecteurs tabulaires, direct |
| [testing](testing.md) | la CLI `test`, le rapport JUnit, la langue, les tests de l'hôte |
| [support](support.md) | ce qui est rendu dans le navigateur, et les limites du rendu |
| [dependencies](dependencies.md) | tout ce dont l'hôte dépend : paquets, ressources, pp-toolkit, Dataworld, services Microsoft, front |
| [references](references.md) | sources externes : Power Fx chez Microsoft, player observé, Fluent UI, Power Fx dans le navigateur |

Présentation et démarrage rapide : [README](../../README.md). Suite du projet : [ROADMAP](../../ROADMAP.md).

## Règles

Ces règles valent pour toute la documentation du projet (`README`, `ROADMAP`, `docs/`). Les pages françaises (`docs/fr/`) font référence ; `docs/en/` en est la traduction, mise à jour avec elles.

**Une information, une maison.** Chaque fait est écrit une fois, dans la page qui en est responsable ; ailleurs, un lien.

| Fait | Maison |
|---|---|
| comportement du moteur, limite de parité d'une formule ou d'un contrôle, relevé au player | [lib `Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/support.md) |
| fonctionnement d'un module de la lib | [lib `Pp.Canvas`, docs](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/) |
| comportement reproduit **à l'écran**, limite de rendu | [support](support.md) |
| fonctionnement interne de l'hôte (CLI, dev server, données réseau) | [hosting](hosting.md), [data](data.md), [testing](testing.md) |
| fonctionnement interne du front | [frontend](frontend.md) et ses pages |
| ce qui passe sur le fil entre le runtime et une UI | [protocole](protocol.md) |
| couplage à un paquet, un format, un service, un outil | [dépendances](dependencies.md) |
| ce qui reste à faire, et pourquoi | [ROADMAP](../../ROADMAP.md) |

Un fait du moteur ne se réécrit pas ici : il se cite par son nom (`RunContext.MediaUrl`, `ITableStore`, `Patch`…) et un lien vers la page concernée de la lib, si le lecteur a besoin du détail. Un lien vers la doc de la lib donne la page, jamais une section : les ancres bougent avec elle.

**Format d'une page de module** : le rôle en tête, suivi de `[Retour]` vers la page qui l'indexe ; **Fichiers** (sauf quand le module tient dans un seul fichier, déjà nommé en tête) ; une section par sujet ; **Étendre** en fin de page.

**Contenu** : l'état courant, pas l'historique ni le récit des travaux. Un relevé au player est une preuve : son verdict et son terrain sont consignés dans la page qui en est responsable ([support](support.md) pour le rendu), pas le déroulé de la mesure.

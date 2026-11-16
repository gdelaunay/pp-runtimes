# Documentation du runtime canvas

| Page | Pour |
|---|---|
| [tests](tests.md) | écrire et lancer les tests d'une app |
| [support](support.md) | savoir ce qui est reproduit et rendu, et les limites |
| [engine](engine.md) | comprendre et modifier le moteur (un fichier par module dans `engine/`) |
| [frontend](frontend.md) | comprendre et modifier le front (un fichier par module dans `frontend/`) |
| [protocole](protocol.md) | messages entre le runtime de dev et un front : champs, clés, valeurs JSON |
| [dépendances](dependencies.md) | tout ce dont le moteur dépend : paquets, ressources embarquées, pp-toolkit, Dataworld, services Microsoft, front |
| [références](references.md) | sources externes : Power Fx chez Microsoft, player observé, Fluent UI, Power Fx dans le navigateur |
| [calcul du thème Fluent](fluent-theme-calcul.md) | le calcul du Theme Designer de Fluent UI v9 que le moteur porte, confronté au player |

Présentation et démarrage rapide : [README](../../README.md). Suite du projet : [ROADMAP](../../ROADMAP.md).

## Règles

Ces règles valent pour toute la documentation du projet (`README`, `ROADMAP`, `docs/`). Les pages françaises (`docs/fr/`) font référence ; `docs/en/` en est la traduction, mise à jour avec elles.

**Une information, une maison.** Chaque fait est écrit une fois, dans la page qui en est responsable ; ailleurs, un lien.

| Fait | Maison |
|---|---|
| comportement reproduit, limite de parité, relevé au player | [support](support.md) |
| fonctionnement interne d'un module du moteur | [engine](engine.md) et ses pages |
| fonctionnement interne du front | [frontend](frontend.md) et ses pages |
| ce qui passe sur le fil entre le runtime et une UI | [protocole](protocol.md) |
| couplage à un paquet, un format, un service, un outil | [dépendances](dependencies.md) |
| ce qui reste à faire, et pourquoi | [ROADMAP](../../ROADMAP.md) |

**Format d'une page de module** (`engine/`, `frontend/`) : le rôle en tête, suivi de `[Retour]` vers la page qui l'indexe ; **Fichiers** (sauf quand le module tient dans un seul fichier, déjà nommé en tête) ; une section par sujet ; **Étendre** en fin de page.

**Contenu** : l'état courant, pas l'historique ni le récit des travaux. Un relevé au player est une preuve : son verdict et son terrain sont consignés dans [support](support.md) (méthode : [références](references.md#méthode-dun-relevé-au-player)), pas le déroulé de la mesure.

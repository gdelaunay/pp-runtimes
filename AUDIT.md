# Audit juridique — pp-runtimes

Fait ici, avant l'extraction de Pp.Canvas : le contenu audité (catalogue, icônes, fixtures) partira avec le fork, et un audit fait sur les sources avant l'extraction se transporte tel quel.

Modèle : l'audit d'anonymisation et de conformité de pp-toolkit, commits `3e36cc0` à `49ce05a` (14 novembre 2026) — licences tierces et non-affiliation (`3e36cc0`), fiches de connecteurs non versionnées (`378a951`), environnement de test anonymisé et descriptions Microsoft retirées du catalogue (`49ce05a`).

Déjà posé ici sur le même modèle, rien à refaire : `THIRD-PARTY-NOTICES.md` (paquets .NET du binaire, port Fluent UI, licences du bundle front), non-affiliation et interopérabilité dans les trois README, API non documentées signalées.

## Items à traiter

1. **Descriptions Microsoft du catalogue** : `canvas/reference/controls.json` (2 435) et `app-screen.json` (26), non lues par le moteur (utiles à un futur pp-studio : documentation des propriétés dans l’inspecteur). pp-toolkit les a retirées (`49ce05a`).
   - Décision : **garder, écart assumé** (une ligne factuelle par propriété, documentation de référence). Provenance documentée dans `THIRD-PARTY-NOTICES.md`.
2. **Licence** (`B1` de l'audit technique, clos) : décision à prendre — elle vaudra aussi pour Pp.Canvas. pp-toolkit n'en a pas non plus : suivre, ou en poser une.

Les items traités sont retirés de ce document au fil des commits ; les choix sont notés sous chaque item (« Décision »).

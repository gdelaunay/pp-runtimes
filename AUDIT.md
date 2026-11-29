# Audit avant publication — pp-runtimes

Audit du 15 novembre 2026, commit `51c35a6`. Passe large sur les deux briques ; la fidélité à Power Apps et à Dataverse n'a pas été évaluée.

## Résumé

- Tout compile, les tests passent, aucune dépendance vulnérable en production, la doc technique est exacte dans l'ensemble.
- **Un bloquant** : pas de `LICENSE` (B1). L'historique Git garde les noms du tenant de test et les adresses d'auteur (accepté, pas de réécriture sauf élément sensible).
- Les items traités sont retirés de ce document au fil des commits.
- Les choix sont notés sous chaque item (« Décision »). Reste à trancher à la fin : l'audit juridique (B1, L2).
- Le runtime canvas est correctement fermé : boucle locale seule, hôte et origine filtrés, aucune traversée de chemin.
- Aucune écriture vers un environnement réel sans `--env`, `--dataverse` ou une variable `PP_CANVAS_*`.
- Les défauts de correction sont des cas d'erreur mal traités, pas des résultats faux.
- La livraison n'est pas prête : licence, et release sur étiquette jamais jouée sur une forge (B1, B4) — la CI de tests, elle, est vérifiée sur Forgejo et ses deux runners.
- Non exécuté : clone neuf du dépôt, tests en direct, binaire sur une machine sans .NET.

---

## 1. Sécurité

Items traités.

## 2. Correction et robustesse

Items traités.

## 3. Architecture

Items traités ; la taille de `Runtime` est assumée (une seule classe en fichiers partiels, tout l’état privé partagé).

## 4. Performance

Items traités. Le premier lancement du binaire Windows non signé attend l'analyse antivirus (~15 s compressé, ~30 s sans compression) ; la signature est remise à plus tard.

## 5. Build et release

- **[Bloquant] B1 — Pas de `LICENSE`.** Comme pp-toolkit, qui n'en a pas non plus. Posés sur son modèle : `THIRD-PARTY-NOTICES.md` (paquets .NET du binaire, port Fluent UI, licences du bundle front générées par Vite), non-affiliation et interopérabilité dans les trois README, API non documentées signalées.
  - Décision : pas de licence pour l'instant ; à trancher plus tard, avec l'audit juridique (L2).
- **B4 — CI vérifiée sur Forgejo, release à jouer** : `.github/workflows/`, lu par les deux forges (Forgejo en repli ; tests sur Windows et Linux, runners self-hostés aux labels `ubuntu-latest` / `windows-latest`). Verts sur les deux runners : tests du front, du runtime canvas et de Dataworld ; runtime canvas contre Dataworld (`scripts/dataworld-tests.sh`). Jamais joués sur une forge : la release sur étiquette `v*` (gate : tag == version du csproj, tests ; puis `publish.mjs` pour `win-x64`, `linux-x64`, `osx-arm64` depuis Linux, binaires attachés à la release par `scripts/ci-release-asset.mjs`) — publication croisée à vérifier au premier tag ; et `powerfx.yml` (chaque lundi, dernière version de Power Fx, `scripts/powerfx-latest.sh`), à lancer à la main avec une version imposée.

## 6. Dépendances

- **L2 — Contenus tiers à soumettre à l'audit juridique** : `canvas/reference/controls.json` (extrait de Studio), `canvas/reference/icons-rendered.json` et `canvas/frontend/react/src/classic-icons.json` (tracés des 180 icônes relevés au player), fixtures `.msapr` et `.msapp`. Les descriptions Microsoft de `controls.json` (2 435) et `app-screen.json` (26), non lues par le moteur, sont gardées pour l'instant (pp-toolkit les a retirées, `49ce05a`).
  - Décision : audit juridique à faire plus tard. Référence : l'audit d'anonymisation et de conformité légale de pp-toolkit, commits `3e36cc0` à `49ce05a` (14 novembre 2026) — `3e36cc0` licences tierces et non-affiliation, `378a951` fiches de connecteurs non versionnées, `49ce05a` environnement de test anonymisé et descriptions Microsoft retirées du catalogue.

## 8. Documentation

Items traités ; la licence du README racine attend B1.

---

## Plan d’action

**Méthode de travail** : Claude avance en autonomie, un item ou un lot cohérent à la fois, dans l'ordre ci-dessous, vite et sans effort gaspillé. À la fin de chaque lot : tests lancés, item retiré de ce document, puis arrêt pour faire valider la solution et confirmer le commit (message proposé). Les décisions déjà notées (« Décision ») ne se rediscutent pas.

**Plus tard**

1. B1 et L2 : licence et contenus relevés, après l'audit juridique (dont les descriptions Microsoft du catalogue). (S)
2. B4 : jouer la CI sur les forges et corriger ce qui casse (noté dans `canvas/ROADMAP.md`). (S)

**À vérifier à la fin**

- Tests en direct `SharePointTests` et `TabularTests` sur les fixtures anonymisées : `az login` sur le tenant de test, puis `PP_CANVAS_CONNECTORS_ENV`, `PP_CANVAS_SHAREPOINT_SITE` et `PP_CANVAS_SQL_SERVER` ([testing](canvas/docs/fr/engine/testing.md)). Non joués depuis l'anonymisation.
# Consignes pour les agents

## Documentation en deux langues

- La doc française fait référence : `README.md`, `canvas/docs/fr/`, `database/docs/fr/`. L'anglais en est la traduction : `README.en.md` (racine, `canvas/`, `database/`), `canvas/docs/en/`, `database/docs/en/`, même arborescence.
- **Toute modification d'une page française se reporte dans sa traduction, dans le même commit** : même fichier, mêmes sections, mêmes tableaux, mêmes liens. Une page ajoutée, déplacée ou supprimée l'est des deux côtés.
- Les ancres changent avec la langue (`#réactivité` → `#reactivity`) : un lien vers une section anglaise vise le titre anglais.
- Restent en français seulement : `canvas/ROADMAP.md`, `AUDIT.md`, les fiches de relevé. Les citations relevées sur le player (« Aucun élément à afficher », messages de Studio et de Dataverse) restent en français dans la doc anglaise : c'est ce que l'app affiche.
- Règles de contenu (une information, une maison ; état courant, pas l'historique) : [canvas/docs/fr/README.md](canvas/docs/fr/README.md#règles).

## Commits

Une ligne en français, préfixée par le type et la brique : `feat(canvas) : …`, `docs(canvas) : …`, `fix(dataworld) : …`.

## Messages

Messages du moteur, de Dataworld et du front en français (texte de référence, clé) et en anglais (`en.json` de chaque brique) : un texte ajouté ou changé passe par `T($"…")` ou ``tr`…` ``, puis `node scripts/i18n-test.mjs --write` et sa traduction dans `en.json`. La CI vérifie que tout est traduit.

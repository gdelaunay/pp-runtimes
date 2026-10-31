# Runtime canvas

Exécution locale des canvas apps Power Apps, hors cloud Microsoft, sur l'interpréteur Power Fx open source.

| Dossier | Rôle |
|---|---|
| `engine/` | Moteur C# (.NET 10) : typage des formules (`AppChecker`), exécution (`Runtime`), tests Test Studio (`TestRunner`) ; `index.mjs` le compile et l'appelle |
| `loader/` | Lecture d'une app (`Src/*.pa.yaml`, `.msapr`, `tests/*.yaml`) → modèle JSON du moteur (`engine/Model.cs`) |
| `reference/` | Catalogue des contrôles (types et défauts des propriétés), extrait de la doc Microsoft par pp-toolkit |
| `frontend/` | Rendu des contrôles modernes (Fluent), à venir |
| `docs/` | [runtime.md](docs/runtime.md) (moteur), [frontend.md](docs/frontend.md) (rendu) |

```
npm install
node run-tests.mjs <dossier de l'app>   # joue tests/*.yaml
npm test                                # app de test engine/fixtures/apps/Runtime
```

Prérequis : Node 22+, SDK .NET 10 (PATH ou `%LOCALAPPDATA%\Microsoft\dotnet`).

Le moteur et le loader viennent de pp-toolkit (`engine/fx/`, `validators/pa-formulas/model.mjs`) ; le contrat entre les deux est le modèle JSON. Pris en charge et limites : section « Exécution locale » de `docs/tests.md` de pp-toolkit.

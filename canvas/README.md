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

Point de départ : le runtime de tests de pp-toolkit (octobre 2026). Les deux projets évoluent séparément ; le loader produit le modèle JSON lu par le moteur (`engine/Model.cs`).

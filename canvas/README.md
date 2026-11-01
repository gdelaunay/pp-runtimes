# Runtime canvas

Exécution locale des canvas apps Power Apps, hors cloud Microsoft, sur l'interpréteur Power Fx open source.

| Dossier | Rôle |
|---|---|
| `engine/` | Moteur C# (.NET 10) : chargement d'une app, typage, exécution, tests Test Studio ; CLI `pp-canvas` |
| `reference/` | Catalogue des contrôles (types et défauts des propriétés), extrait de la doc Microsoft par pp-toolkit, embarqué dans le moteur |
| `frontend/` | Rendu des contrôles modernes (Fluent), à venir |
| `docs/` | [runtime.md](docs/runtime.md) (moteur), [frontend.md](docs/frontend.md) (rendu) |

```
dotnet run --project engine/src -- test <dossier de l'app>   # joue tests/*.yaml
dotnet test engine                                           # tests du moteur
```

Prérequis : SDK .NET 10.

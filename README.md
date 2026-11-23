# pp-runtimes

[English](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/README.en.md)

Runtimes locaux pour Power Platform : faire tourner et tester une canvas app Power Apps sur sa machine ou en CI, sans service Microsoft.

| Brique | Rôle |
|---|---|
| [canvas/](canvas/README.md) | runtime des canvas apps : charge une app exportée, type ses formules comme Studio, joue ses tests Test Studio, l'affiche dans un navigateur |
| [database/](database/README.md) | Dataworld : service local qui répond comme la Web API Dataverse, sur SQLite, d'après le `.msapr` d'une app |

Les deux briques sont indépendantes : le runtime canvas parle à Dataworld comme à un environnement Dataverse, par HTTP.

Projet indépendant, non affilié à Microsoft ni approuvé par Microsoft. Les formats et comportements de Power Apps et de Dataverse qu'il prend en charge ont été relevés par observation (fichiers exportés, résultats dans Studio et le player), pour l'interopérabilité. Microsoft, Power Platform, Power Apps, Power Fx et Dataverse sont des marques du groupe Microsoft.

## Démarrage

Prérequis : SDK .NET 10 ; Node.js pour le front du runtime canvas.

```
# front du runtime canvas, à construire une fois
cd canvas/frontend/react && npm ci && npm run build

# ouvrir une app dans un navigateur (http://localhost:5180)
dotnet run --project canvas/engine/src -- dev chemin/MonApp

# jouer ses tests Test Studio
dotnet run --project canvas/engine/src -- test chemin/MonApp

# servir ses tables Dataverse (http://localhost:5555)
dotnet run --project database/src -- serve chemin/MonApp/MonApp.msapr
```

Tests : `dotnet test canvas/engine`, `dotnet test database`, `npm test` dans `canvas/frontend/react`.

Messages en français ou en anglais : `PP_LANG` (`fr`, `en`), sinon la langue du système ; la page du runtime canvas suit celle du navigateur.

## Licence

À définir. Composants tiers redistribués : [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Développement

CI : `.github/workflows/`, lu par les deux forges (Forgejo en repli, runners self-hostés Linux et Windows ; tests des deux briques et du front, couverture des traductions ; binaires attachés à la release sur étiquette `v*`). `scripts/dataworld-tests.sh` joue les tests en direct du runtime canvas contre Dataworld, en local comme en CI.

`_upstream/` (ignoré de Git) : clones de référence, à faire à la main : pp-toolkit (fiches de relevé Studio, dont `reference/app-settings.md`), [winjs](https://github.com/winjs/winjs) (comportement des contrôles classiques), [fluentui](https://github.com/microsoft/fluentui) (`@fluentui/react-components` v9), [canvas-app-visualizer](https://github.com/ECas95/canvas-app-visualizer) (analyseur statique Blazor WASM + Power Fx).

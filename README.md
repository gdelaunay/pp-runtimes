<div align="center">

<img src="assets/canvas.svg" alt="Canvas" width="72" height="72" />
<img src="assets/flow.svg" alt="Flow, à venir" width="72" height="72" />

# pp-runtimes

**Faire tourner et tester une canvas app Power Apps sur sa machine ou en CI, sans service Microsoft.**

[![CI](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/ci.yml/badge.svg)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/ci.yml)
[![Release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/release.yml/badge.svg)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/release.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512bd4)](https://dotnet.microsoft.com)
[![pp-canvas-runtime](https://img.shields.io/badge/pp--canvas-runtime-v0.2.1-C93C71)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases/latest)
[![Power Fx](https://img.shields.io/badge/Power%20Fx-1.8.1--pp-742774)](https://forgejo.gdelaunay.fr/gdelaunay/pp-power-fx)

[**English**](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/README.en.md) · [**Documentation canvas**](canvas/docs/fr/README.md) · [**Binaire canvas**](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) · [**Notices tierces**](THIRD-PARTY-NOTICES.md)

</div>

---

<img src="assets/canvas-runtime.png" alt="Le runtime canvas : une canvas app Power Apps rendue dans le navigateur, panneau des écrans à gauche, réglages de la sous-fenêtre à droite" />

Le runtime canvas ouvre une app exportée (`.msapp` ou `.msapr`) et la restitue dans un navigateur : formules évaluées en Power Fx, typé par inférence comme Studio le fait, écran par écran. Les comportements du player ont été relevés par observation et reproduits fidèlement, jusqu'aux messages et aux pixels. Ses tests Test Studio tournent en tête à tête avec le même moteur.

| Brique | Rôle |
|---|---|
| <img src="assets/canvas.svg" width="28" align="absmiddle" alt="" /> [canvas/](canvas/README.md) | runtime des canvas apps : charge une app exportée, type ses formules comme Studio, joue ses tests Test Studio, l'affiche dans un navigateur |
| <img src="assets/flow.svg" width="28" align="absmiddle" alt="" /> *flow* | runtime local des flux — pas encore créé dans ce dépôt |

Les briques sont indépendantes : le runtime canvas parle à Dataworld (autre dépôt) comme à un environnement Dataverse, par HTTP. Le cœur canvas partagé (modèle, typage, évaluation, Test Studio) est sorti de ce dépôt : c'est la bibliothèque [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas), publiée en paquets sur le [feed Forgejo](https://forgejo.gdelaunay.fr/gdelaunay/-/packages) et consommée ici comme n'importe quel paquet — elle servira aussi un pp-studio.

## Démarrage

Sans rien installer : `pp-canvas-runtime` est un binaire autonome, front embarqué, sur la [release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) (`win-x64`, `linux-x64`, `osx-arm64`).

```
pp-canvas-runtime                         # seul : dev, la page s'ouvre dans le navigateur
pp-canvas-runtime dev chemin/MonApp       # la page sur http://localhost:5180
pp-canvas-runtime test chemin/MonApp      # les suites Test Studio de l'app
```

Dataworld, le service de données local, est un outil .NET (`Pp.Dataworld`) à installer depuis le feed Forgejo : voir son [dépôt](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld).

Depuis le dépôt (prérequis : SDK .NET 10 et accès au [feed Forgejo](https://forgejo.gdelaunay.fr/gdelaunay/-/packages) — le moteur vient du paquet `Pp.Canvas` ; Node.js pour le front du runtime canvas) :

```
# front du runtime canvas, à construire une fois
cd canvas/frontend/react && npm ci && npm run build

# ouvrir une app dans un navigateur (http://localhost:5180)
dotnet run --project canvas/engine/src -- dev chemin/MonApp

# jouer ses tests Test Studio
dotnet run --project canvas/engine/src -- test chemin/MonApp
```

Tests : `dotnet test canvas/engine` (l'hôte — les suites du moteur vivent avec la lib), `npm test` dans `canvas/frontend/react`.

Messages en français ou en anglais : `PP_LANG` (`fr`, `en`), sinon la langue du système ; la page du runtime canvas suit celle du navigateur.

## Documentation

| Page | Contenu |
|---|---|
| [canvas/docs/fr/README.md](canvas/docs/fr/README.md) | index de la documentation du runtime canvas |
| [lib `Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/) | moteur : formules, réactivité, contrôles, tables, Test Studio, parité |
| [canvas/docs/fr/support.md](canvas/docs/fr/support.md) | rendu de chaque contrôle, relevé contre le player |

## Licences tierces

Composants tiers redistribués : [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Licence

Aucune pour ce dépôt. Les briques qui en sortent sont publiées sous leur licence : [MIT](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/LICENSE) pour `Pp.Canvas` et le fork Power Fx.

## Développement

CI : `.github/workflows/`, lu par les deux forges (Forgejo en repli, runners self-hostés Linux et Windows ; tests de la brique et du front, couverture des traductions).

Release (`release.yml`, sur étiquette `v*`) : le tag doit porter la version de `canvas/engine/src/PpCanvas.csproj`, les suites sont rejouées, puis trois binaires autonomes `pp-canvas-runtime` (win-x64, linux-x64, osx-arm64) avec le front embarqué sont attachés à la [release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) avec les notices tierces — le miroir les reprend sur GitHub. Le badge `pp-canvas-runtime` du haut de la page suit l'étiquette. Seule la brique canvas est publiée, et ce dépôt ne publie rien sur NuGet — `Pp.Canvas` et `Pp.Canvas.Fixtures` viennent du [dépôt de la lib](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas), consommés ici en versions épinglées.

---

<sub>Projet indépendant, non affilié à Microsoft ni approuvé par Microsoft. Les formats et comportements de Power Apps et de Dataverse qu'il prend en charge ont été relevés par observation (fichiers exportés, résultats dans Studio et le player), pour l'interopérabilité. Microsoft, Power Platform, Power Apps, Power Fx et Dataverse sont des marques du groupe Microsoft.</sub>

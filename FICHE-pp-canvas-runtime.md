# Fiche — renommer l'exécutable `pp-canvas` en `pp-canvas-runtime`

Fiche de dév, française seule (hors doc bilingue), à supprimer une fois le mouvement fait.

**Pourquoi.** Trois choses portent `pp-canvas` : le dépôt de la lib, le paquet `Pp.Canvas`, et l'exécutable de ce dépôt. L'exécutable n'est ni la lib ni son paquet — c'est un hôte. Il prend le nom de la brique qu'il sert (`pp-canvas-runtime`), la lib garde le sien.

**Ce qui ne change pas.** Le paquet `Pp.Canvas` et ses versions épinglées ; le dépôt `gdelaunay/pp-canvas` — **77 occurrences** de cette URL dans ce dépôt, ce sont des liens, pas le nom de l'exe ; le nom du projet (`pp-runtimes`) ; `RootNamespace` et l'espace de noms `PpCanvas` en C#.

## État des lieux

~107 occurrences non-URL dans 40 fichiers. Les prises réelles :

| Prise | Où |
|---|---|
| nom d'assembly | `canvas/engine/src/PpCanvas.csproj:8` (`<AssemblyName>`), `:38` (`TrimmerRootAssembly`) |
| contrat d'accessoires | `src/PpCanvas.csproj:72` de la lib : `<InternalsVisibleTo Include="pp-canvas" />` — l'exe ne compile plus si l'assembly change sans que la lib suive |
| textes du CLI | `canvas/engine/src/Program.cs` (3 lignes d'usage en commentaire, 3 `T($"…")`), `canvas/engine/src/Hosting/DevServer.cs:69,102` |
| clés i18n | `canvas/engine/src/en.json` — 10 lignes : la clé est le texte français, le nom y est écrit deux fois (clé + valeur anglaise) |
| artefacts | `.github/workflows/release.yml:78,79`, `scripts/ci-release-asset.mjs:6` |
| front | `package.json:2` (`pp-canvas-frontend`), `index.html:6` (`<title>pp-canvas preview</title>`), `src/explorer.tsx:14` (`pp-canvas.lastDir`), `src/savedata.ts:16` (`pp-canvas:savedata:<app>`) |
| tests | `canvas/engine/tests/CliTests.cs:33`, `AppRegistryTests.cs:135` (noms de fichiers temporaires), 4 assertions dans `explorer.test.tsx`, mentions en commentaires (`main.tsx`, `live.test.tsx`, `render.test.tsx`, `testdata.ts`) |
| doc | `README.md`/`.en.md` (racine et `canvas/`), `canvas/ROADMAP.md`, `THIRD-PARTY-NOTICES.md`, `canvas/docs/{fr,en}/` : `testing`, `dependencies`, `hosting`, `protocol`, `frontend`, `database/docs/{fr,en}/database.md`, `database/README.{md,en.md}` |
| non concerné | `scripts/dataworld-tests.sh` (il nomme `dataworld.dll`, pas l'exe), `AGENTS.md` (sa mention désigne le dépôt de la lib), `database/src/Dataworld.csproj` (`AssemblyName` = `dataworld`) |

## Décision à prendre avant

- **Clés de stockage navigateur** (`pp-canvas.lastDir`, `pp-canvas:savedata:<app>`) : soit elles suivent le nom (une app ouverte ailleurs sur la machine perd son dernier dossier et ses données enregistrées), soit elles restent — le nom n'apparaît que dans `localStorage`, personne ne le lit. **Proposition : elles restent**, et la fiche le consigne.
- **La release `v0.2.0`** publiée garde ses assets `pp-canvas-v0.2.0-*` ; les renommer à la main sur les deux forges laisse le miroir GitHub désynchronisé (le miroir reprend le nom du tag et des assets à la prochaine synchronisation). **Proposition : on ne touche pas** — le nom nouveau apparaît au tag suivant.

## Le mouvement, dans l'ordre

1. **Lib d'abord** (`pp-canvas`) : ajouter le nom d'assembly à l'IVT, publier `0.1.4`. Pendant un cycle, ouvrir les deux noms (`pp-canvas` et `pp-canvas-runtime`) pour que la lib published serve l'un ou l'autre hôte. Prompt de la passe : plus bas.
2. **Ici, le code** : `AssemblyName`, `TrimmerRootAssembly`, `Program.cs` (usage), `DevServer.cs` (messages). Puis `node scripts/i18n-test.mjs --write` — les clés ont changé, `en.json` se retrouve ; traduire les nouvelles entrées (la CI est garde-fou là-dessus). Les tests hôte qui consomment les internes de la lib ne passent que si 1) est publié et épinglé : bump de `PackageReference Include="Pp.Canvas"` de `[0.1.3]` à `[0.1.4]`, ici et dans `canvas/engine/tests/PpCanvas.Tests.csproj` pour `Pp.Canvas.Fixtures`.
3. **Ici, la sortie** : `release.yml` (chemin de publish, nom d'asset), `scripts/ci-release-asset.mjs` (commentaire).
4. **Ici, le front** : `package.json` (`pp-canvas-runtime-frontend`), `index.html` (titre) — les clés de stockage restent, décision ci-dessus.
5. **Ici, la doc, fr + en dans le même commit** : d'abord les pages touchées (`README` racine et `canvas/`, `canvas/ROADMAP.md`, `THIRD-PARTY-NOTICES.md`, `canvas/docs/{fr,en}/`, `database/*`), en gardant à l'œil la distinction exe / URL de dépôt.
6. **Vérifier** : `dotnet test canvas/engine`, `dotnet test database`, `npm test` dans `canvas/frontend/react`, `node scripts/i18n-test.mjs` ; puis un `publish` local d'une cible et la page servie (le message « front non embarqué » porte le nom).

## Garde-fou de la passe de remplacement

Ne jamais remplacer à l'aveugle : le motif `pp-canvas` attrape l'URL du dépôt.

```bash
# ce qui reste à faire, fichier par fichier, hors liens vers le dépôt
git ls-files -z | xargs -0 grep -c "pp-canvas" | grep -v ":0$" | while IFS=: read -r f c; do
  u=$(grep -o "gdelaunay/pp-canvas" "$f" | wc -l); n=$(grep -o "pp-canvas" "$f" | wc -l)
  [ $((n-u)) -gt 0 ] && printf "%3d  %s\n" $((n-u)) "$f"; done
# après la passe : la liste ne doit plus contenir que les URL du dépôt
git grep -c "pp-canvas" | sort            # attendu : uniquement des lignes gdelaunay/pp-canvas
```

## Prompt pour la passe dans `pp-canvas` (la lib)

> Renomme le consommateur d'internes : l'exécutable hôte de `pp-runtimes` passe de `pp-canvas` à `pp-canvas-runtime`. Dans `src/PpCanvas.csproj`, l'`ItemGroup` d'`InternalsVisibleTo` (l. 66-74) ouvre déjà ses internes à `pp-canvas` — ouvre-les aux deux noms pendant un cycle, commentaire à jour (il dit « l'exe pp-canvas »), et rien d'autre ne bouge côté lib : le nom du paquet `Pp.Canvas` et le namespace `PpCanvas` restent. Monte `<Version>` à `0.1.4`, `dotnet test`, puis commit et étiquette `v0.1.4` pour que le workflow de release publie le paquet sur le feed — message de commit et texte de la release en français, une ligne, type `feat :`. Ne supprime pas l'ancienne ouverture `pp-canvas` sans le demander : `pp-runtimes` ne l'enlèvera qu'après avoir basculé son `AssemblyName`.

## Après

- Supprimer cette fiche.
- `canvas/ROADMAP.md`, § *Sortie de ce dépôt* : le nom de l'exe n'y apparaît pas encore — y ajouter `pp-canvas-runtime` quand le studio se nommera, pour que la chaîne soit lisible (`pp-canvas-runtime` aujourd'hui, `pp-canvas-studio` demain).
- `pp-toolkit` n'a rien à faire : il ne nomme pas l'exécutable, il ne consomme que le paquet (deux commentaires mentionnent le dépôt `pp-canvas` comme modèle de workflow, ce sont des liens de fait, pas le nom de l'exe).

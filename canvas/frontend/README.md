# Frontend d'HyperpowerApps (plan — idée, rien de codé)

> Note de conception, à lire comme une **exploration**. Aucun frontend n'existe. Elle prolonge la [roadmap](../ROADMAP.md) du moteur d'exécution et suppose ses acquis : le callback `onUpdate` du runtime comme source de vérité (`Runtime.OnUpdate`, fait : [réactivité](../docs/engine/runtime.md#réactivité)), les fonctions canvas à effets (en grande partie faites). Ce qui suit vise d'abord les contrôles modernes (Fluent) ; les classiques suivent, voir *Limites*.

## Le point qui rend le frontend bon marché (et les limites)

Deux faits, vérifiés en lisant l'écosystème Fluent, pas en le réinventant :

1. **Power Apps a construit ses contrôles modernes sur Fluent.** Même design system, mêmes jetons. Le « catalogue de contrôles → composants » des contrôles modernes est donc un **mapping quasi 1:1** vers des composants existants, pas une écriture de rendu. `Button`, `TextInput`, `Dropdown`, `ComboBox`, `Checkbox`, `Toggle`, `Slider`, `SpinButton`, `Rating`, `Label`, etc. existent déjà ; `Gallery`, `Form`, `Table` se **montent** à partir des primitives Fluent (`FluentList`, `FluentTable`, `FluentForm`) au lieu de s'inventer. Coût réel : du câblage (props Power Apps ↔ props Fluent), des **semaines**, pas des mois de création.
2. **`@fluentui/web-components` sont agnostiques du framework.** Les mêmes `<fluent-*>` personnalisables se rendent identiques pilotés depuis React et depuis du JS vanilla. Donc le renderer n'est pas écrit deux fois pour les deux plans ci-dessous : **Fluent WC est la couche commune**. C'est ce qui rend la bascule React → htmx bon marché au lieu de coûteux, et c'est le contraire du « tu devras tout réécrire » qu'on pourrait craindre.

**Le frontend est le morceau le moins risqué du projet.** La difficulté reste la pile d'exécution (réactivité, fonctions à effets, délégation : voir la [roadmap](../ROADMAP.md)). Le « joli » est presque gratuit — d'où la stratégie : valider le dur d'abord (le test runner sans rendu, fait), et le frontend quand le modèle d'état est prouvé.

**Limites à poser franchement :**
- *Périmètre* : les composants PCF custom ne se rendront pas fidèlement. C'est une frontière de scope, pas un bug.
- *Contrôles classiques, plus tard* : dans le player, ils sont écrits en [WinJS](https://github.com/winjs/winjs) (MIT, archivé), propriétés réactives (`getValue`/`setValue`, un `onChangeX` par propriété ; voir [références](../docs/references.md#player-power-apps-observé)). WinJS sert de référence de comportement, pas de dépendance : réimplémenter le petit sous-ensemble utilisé (rectangle, label, bouton, saisie, galerie, icône, image…), propriétés tirées du catalogue de `reference/`.
- *Ce qui n'est PAS offert* : la **sémantique runtime** — focus, sélection de ligne de galerie, état d'un contrôle après `Reset`, navigation d'écran, délégation sur les vraies données. Ces comportements ne viennent pas de Fluent, ils viennent du moteur et de l'orchestration. Le rendu cache la difficulté, il ne la supprime pas.

## Le protocole, commun aux deux plans

Le contrat ne change pas selon le front : un WebSocket dans les deux sens (événements ordonnés, pas de requête HTTP par frappe). Le moteur envoie **un lot par action**, le front l'applique en une frame et renvoie des événements.

**Descendant** : ce qui a changé pendant l'action.

```json
{ "ack": 42, "busy": false,
  "screen": { "name": "Liste", "elements": [ … ] },
  "rows": { "galItems": ["@1", "@3", "@2"], "galSous#@1": ["@7"] },
  "selected": { "galItems": "@3" },
  "props": { "lblNom.Text#@3": "B", "Label1.Color": "#000000ff" } }
```

- `screen` : seulement en arrivant sur un écran ; arbre statique : `elements` (nom, type de contrôle, parent, définition pour une instance de composant, dans l'ordre des sources), `components` (contrôles de chaque définition utilisée ; ceux d'une instance ont pour clé `cmpA/…`).
- `rows` : identités des lignes dans l'ordre de `Items`, par galerie et ligne englobante. Le moteur nomme une ligne par l'identité de son enregistrement (`@n`, ou `clé=valeur` pour une table), comme Power Apps la suit ([fiche](../docs/fiche-galeries.md)) : un tri ou une suppression n'envoie que cette liste.
- `selected` : identité de la ligne sélectionnée.
- `props` : clé de la cellule (`lblNom.Text#@3`) → valeur. Seulement les propriétés qui se rendent : ni comportement, ni `Items`, `Selected`, `AllItems`. Vide → `null`, erreur → `{"error": …}`, couleur → `#rrggbbaa`, date → ISO, enum → sa valeur, image → URL servie par l'hôte.
- `ack` : événement traité (0 : démarrage ; `null` : échéance d'un timer) ; `error` : son erreur (cible inconnue, formule en échec) ; `busy` : `{"busy": true}` seul quand une action dure plus de 150 ms (Dataverse, connecteur), `false` dans le message qui la clôt.

**Montant** :

```json
{ "seq": 42, "input": "txtNom.Text#@3", "value": "Alph" }
{ "seq": 43, "change": "txtNom#@3" }
{ "seq": 44, "select": "btnOk#@3" }
{ "seq": 45, "viewport": "galItems", "from": 0, "count": 60 }
```

- `input` : saisie seule ; `change` : `OnChange`. Le front les envoie selon `TriggerOutput` (moderne) ou `DelayOutput` (classique), reçus comme les autres propriétés.
- `select` : `OnSelect`, ligne désignée par son identité.
- `viewport` : lignes visibles d'une galerie. Toutes les identités sont envoyées, les valeurs seulement pour les lignes visibles (50 premières par défaut).

**Côté front** : un champ qui a le focus garde sa valeur locale tant que ses événements sont en vol, et ignore les valeurs d'un `ack` plus ancien (sinon le texte saute pendant la frappe).

**Côté hôte** : une action à la fois (le moteur n'est pas thread-safe), frappes en attente fusionnées par clé.

**Le point clé** : `Select`/`SetProperty` des tests (`docs/tests.md` (pp-toolkit)) prennent le même chemin dans le moteur que les événements montants. Le front n'est pas requis pour que le protocole serve aux tests.

## Plan v1 — React + Fluent UI v9

Objectif : **vitesse de développement**, pas élégance. Écosystème riche, raccourcis clavier/focus/accessibilité gérés, on valide vite l'adhésion.

- **Composants** : `@fluentui/react-components` v9 (`FluentProvider` + thème Fluent = jetons Power Apps modernes). Mapping `NomDuContrôle → FluentComponent` dans un registre, un `<ControlRenderer>` qui lit les props courantes et rend le Fluent correspondant.
- **État** : un petit **store externe** (`Map<name, value>`) tenu à jour par les paquets WS, consommé via `useSyncExternalStore`. Pas de Redux, pas de framework d'état — le runtime *est* le state, le store n'est qu'un miroir. Une valeur arrive, le composant abonné se re-render, c'est tout.
- **Remontée** : `onClick` → `{seq, select: "Button1"}` sur le WebSocket. Pas d'optimistic UI : le front attend le paquet descendant, cohérent avec un modèle « le moteur est roi ».

Idéal pour le MVP : on démontre `pp apps preview` et une démo parlante en quelques jours de câblage, le temps de prouver que des gens veulent du Power Apps local.

## Plan v2 — htmx + Fluent WC + _hyperscript (low-tech)

Objectif : **disparaître**. Le moteur est le state ; le front ne devrait pas être une app qui synchronise un state, juste une **projection** du state serveur. C'est le modèle htmx. Et sur ce cas précis, htmx est conceptuellement plus juste que React — pas pour la pureté, pour l'adéquation au problème : « le serveur recalcule, le client affiche ».

**Mais htmx ne sert pas ici dans son mode par défaut.** Point important : htmx, tel qu'on le vend, *swap du HTML*. Ce qu'on veut, c'est des **données** (les `props` du lot) appliquées à des composants `<fluent-*>` **déjà en place**. Deux réponses, à combiner :

1. **Abonner htmx au WebSocket, intercepter avant le swap.** L'extension WS d'htmx 2 (`hx-ws`) reçoit le message brut et déclenche `htmx:wsAfterMessage` **avec `event.detail` = texte brut**. On `stopDefault()` et on ne fait jamais de swap : htmx devient le transport, pas le renderer.
2. **`_hyperscript` pour appliquer l'état sans écrire du framework.** La question que j'oubliais, et qui change le plan : c'est quoi une « couche qui applique » sans React ? **_hyperscript** — le DSL de Carson Gross (auteur d'htmx), quelques lignes par élément, orienté événements et effets DOM directs. `on … set …` applique une valeur à un attribut/propriété/`@text` sans composant, sans état, sans build.

```html
<!-- la balise racine écoute le flux d'état -->
<body hx-ws="connect:/ws"
      _="on htmx:wsAfterMessage(event)
           let m = parse(event.detail)          <!-- m = {type:'prop', name, value} -->
           if m.type == 'prop'
             tell #{m.name}                      <!-- sélecteur = le nom de contrôle -->
               set my.value to m.value
             end
           end
         end">
  <fluent-label id="Label1">…</fluent-label>

  <!-- le clic repart par le WS sans une ligne de JS : hx-ws="send" -->
  <fluent-button id="Button1" hx-ws="send">…</fluent-button>
</body>
```

Le `#id` **est** le nom de contrôle Power Apps : `Label1`, `Button1` deviennent les sélecteurs DOM. Pas de mapping composant, la structure HTML *est* la projection de l'arbre `msapp/Controls/*.json`, et l'état arrive par `onUpdate`. C'est plus court que le plan React, et ça n'a pas de cycle de build ni de bundle.

**_hyperscript en détail** (ce que le plan retire vraiment, et ce qu'il rend) :
- *Ce qu'il est* : un langage d'événement minimaliste, ~une dizaine de mots (`on`/`when`/`set`/`tell`/`post`/`trigger`/`halt`), exécuté à la volée dans l'attribut `_`.
- *Pourquoi il tient* : notre seul besoin est `événement → effet DOM`. Pas de logique de composition, pas de state propre. `set` et `tell` suffisent.
- *Ce qu'il ne remplace pas* : la logique conditionnelle complexe, l'état local de composants, la récursivité de rendu. Mais ça n'existe pas dans notre contrat — le moteur tient tout ça.
- *Le risque* : la lisibilité retombe vite, et _hyperscript est un pari plus rare que React ; moins de doc, moins de gens qui connaissent. Acceptable pour une v2, assumé comme *optionnel* : le protocole étant le même, on peut livrer v1 et garder v2 comme un simple autre client.

**Décision réaliste** : **v1 React d'abord** (vitesse, écosystème, on prouve la valeur), **v2 htmx+Fluent WC ensuite** si le produit prend — pas comme réécriture du renderer (les Web Components sont les mêmes), mais comme **second consommateur du protocole**. Et comme les deux partagent Fluent WC, v2 est « une page HTML avec des `<fluent-*>` + un écouteur WS », pas un nouveau frontend.

## Ce qui est vrai dans les deux plans

Le protocole reste identique, donc seul le rendu change :

| | v1 React/Fluent | v2 htmx + _hyperscript |
|---|---|---|
| composants | `@fluentui/react-components` v9 | `<fluent-*>` Web Components |
| état | store externe + `useSyncExternalStore` | le DOM lui-même, `set`/`tell` |
| remontée | `onClick` → WS | `hx-ws="send"` |
| bundle | build, node_modules, thème | une page, quelques attributs |
| effort initial | faible (écosystème) | faible mais moins balisé |
| parité rendu | — | **mêmes composants** via les WC |

## Ordre logique (cohérent avec la roadmap)

1. **Runner de tests headless** (fait) — l'interpréteur + les fonctions à effets, **sans aucun front**. Valide le dur.
2. **Protocole** figé, et le runtime de dev qui le sert (étape 3 de la [roadmap](../ROADMAP.md)).
3. **v1 React/Fluent** sur le protocole — démontre `pp apps preview`.
4. **v2 htmx** sur le même protocole — si le low-tech a du sens une fois la valeur prouvée.

## Ouverture / à vérifier avant d'en faire un argument

- *Licence & droits* : Fluent UI et Web Components sont **MIT** — les *utiliser* est un droit. Les contrôles Power Apps *eux-mêmes* (rendu propriétaire, connecteurs, service) ne sont pas dans le périmètre.
- *Fluent WC et la parité « moderne »* : les WC couvrent-ils tous les contrôles modernes que Power Apps expose, ou React v9 en a-t-il en plus ? À lister avant de promettre une app complète en v2.
- *`useSyncExternalStore`* : la voie la plus propre pour le plan React, mais à confirmer avec le thème Fluent (`FluentProvider`) en contexte de mises à jour externes.
- *hype* : ne pas vendre « on clone Power Apps ». Vendre « un runtime Power Fx qui tourne où on veut, avec un front de ton choix ». Le frontend n'est pas l'argument — le moteur l'est.

Code de référence : `../engine/src/` (le moteur), [ROADMAP.md](../ROADMAP.md) (le plan), `docs/tests.md` (pp-toolkit) (le contrat de tests, même chemin que les événements).

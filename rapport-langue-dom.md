# Rapport langue — relevés DOM du player

Relevé de [fiche-langue-dom.md](fiche-langue-dom.md), 2026-11-17. App « Relevés », gd-dev, player publié, Chrome sous Windows piloté par CDP (chrome-devtools MCP). Les scripts tournent dans le contexte de l'iframe `runtime-app.powerplatform.com`. Chaque valeur est copiée du DOM.

## Passes

| Passe | Compte | `navigator.language` | Locale `Intl` (interface Chrome) | `Language()` |
|---|---|---|---|---|
| FR | French (France) | `fr-FR` | `fr` | `fr-FR` |
| EN | English (United States) | `en` (liste `en, fr-FR, fr, en-US`) | `en-US` | `en` |

Pas de passe allemande : le runtime ne garde que deux locales ([rapport-langue-anglais.md](rapport-langue-anglais.md#a-ce-qui-décide-de-la-langue)).

La passe EN tourne avec `en` et non `en-US` : la langue en tête de la liste de Chrome était « English ». `Language()` rend `en`. Les formats diffèrent de [rapport-langue-anglais.md](rapport-langue-anglais.md) (`en-US`) : voir « Formats » en fin de rapport.

## D1 — `dtSansDonnees`, `dtVide`

| Contrôle | FR | EN |
|---|---|---|
| `dtSansDonnees` | `Cette table n'est connectée à aucunes données` | `This table isn't connected to any data` |
| `dtVide` | `Aucun élément à afficher` | `No items to display` |
| les deux, cellule cachée | `<td colspan="0">We didn't find any data to show at this time</td>` | idem |

- Apostrophe droite (U+0027) dans les deux langues.
- La cellule `td` cachée reste en anglais en français.

## D2 — `frmSansItem`, `frmChargement`

| | FR | EN |
|---|---|---|
| texte (affiché et `aria-live="polite"`, en double) | `Obtention de vos données...` | `Getting your data ...` |
| points de code de la fin | `73 2e 2e 2e` | `61 20 2e 2e 2e` |

- Trois points U+002E dans les deux langues, pas de `…`.
- En anglais, une espace avant les points ; en français, aucune.
- Les deux formulaires rendent le même texte.

## D3 — `frmNom`, Nom vide puis « Soumettre »

| | FR | EN |
|---|---|---|
| message de la carte (`ErrorMessage3`, `<pre>`) | `Nom est obligatoire.` | `Nom is required.` |
| bandeau du player | `Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Nom ». Veuillez la corriger et réessayer.` | `An entry is required or has an invalid value. Field(s) with problems: 'Nom'. Please correct and try again.` |

- Le message de la carte est complet dans le DOM ; le « … » de l'écran n'est qu'une troncature d'affichage.
- Le bandeau est dans la page hôte (`apps.powerapps.com`), hors iframe : `<div id="MessageBar…" class="ms-MessageBar-text" role="alert" aria-live="assertive">`, avec un bouton « Fermer » / « Close ».
- En français, des espaces insécables (U+00A0) encadrent le nom du champ : `«&nbsp;Nom&nbsp;»`. Apostrophes U+2019.
- Le champ porte alors `aria-invalid="true"`, son `aria-label` reste `Nom`.

## D4 — `cmbB`, fermé puis ouvert

| | FR | EN |
|---|---|---|
| bouton (fermé), texte | `Find items` | `Find items` |
| bouton, `role` | `button`, `aria-haspopup="dialog"`, `aria-expanded` | idem |
| bouton, `aria-describedby` | `Ouvrez la fenêtre contextuelle pour sélectionner des éléments.` | `Open popup to select items.` |
| région live à l'ouverture (`div.a11y`, `aria-live="assertive"`) | `Nombre d’éléments&nbsp;: 15` | `Number of items: 15` |
| fenêtre | `role="dialog"`, `aria-modal="true"`, sans nom | idem |
| champ de recherche | `input type="text" role="searchbox" placeholder="Find items"`, sans `aria-label` | idem |
| liste | `ul role="listbox" aria-multiselectable="true"`, sans nom | idem |
| options | `li role="option" aria-selected="false" aria-posinset="1" aria-setsize="15"`, texte `Item 1` … `Item 15` | idem |

- Pas de bouton chevron distinct : le contrôle entier est le bouton.
- « Find items » (texte et placeholder) reste en anglais en français.

## D5 — `dpB`, fermé

| | FR | EN |
|---|---|---|
| champ | `input type="text"` en lecture seule, valeur `12/11/2026`, sans nom | valeur `November 12, 2026`, sans nom |
| bouton (`div role="button"`) | `aria-label="12/11/2026. Ouvrir le calendrier pour sélectionner une date"` | `aria-label="11/12/2026. Open calendar to select a date"` |

- La date du nom accessible suit la locale de l'interface Chrome (`Intl`), pas la langue du player. Avant la relance de Chrome en anglais (compte EN, `Intl` encore `fr`), le libellé était `12/11/2026. Open calendar to select a date`.

## D6 — `dpB`, calendrier ouvert

| | FR | EN |
|---|---|---|
| fenêtre | `role="dialog"`, sans nom | idem |
| en-tête | `jeudi`, `novembre`, `12`, `2026` | `Thursday`, `November`, `12`, `2026` |
| liste des mois | `select aria-label="Mois"`, `janvier` … `décembre` | `select aria-label="Month"`, `January` … `December` |
| liste des années | `select aria-label="Année"`, 1970 … 2050 | `select aria-label="Year"` |
| mois précédent / suivant | `aria-label="Mois précédent"`, `"Mois suivant"` | `"Previous Month"`, `"Next Month"` |
| légende du tableau | `novembre 2026` | `November 2026` |
| jours de la semaine (`abbr`) | `dim` … `sam`, `title` `dimanche` … `samedi` | `Sun` … `Sat`, `title` `Sunday` … `Saturday` |
| un jour | `aria-label="Sun Nov 01 2026"` | `aria-label="Sun Nov 01 2026"` |
| jour choisi | `aria-label="Thu Nov 12 2026. Sélectionné."` | `aria-label="Thu Nov 12 2026. Selected."` |
| boutons | `OK`, `Annuler` | `Ok`, `Cancel` |
| région live | `div aria-live="polite"`, vide | idem |

- Les jours suivent le format `Date.toDateString()` en anglais dans les deux langues ; seul le suffixe est traduit.
- La semaine commence le dimanche dans les deux langues.

## D7 — `dpVideB`, fermé

| | FR | EN |
|---|---|---|
| placeholder | `31/12/2001` | `December 31, 2001` |
| bouton | `aria-label="Ouvrir le calendrier pour sélectionner une date"` | `aria-label="Open calendar to select a date"` |

## D8 — `attB`

| État | FR | EN |
|---|---|---|
| vide, textes | `There is nothing attached.`, `Attach file` | idem |
| vide, champ | `input type="file" aria-label="Attach file" title=" "` | idem |
| champ natif (valeur lue par l'arbre d'accessibilité, langue de Chrome) | `Aucun fichier choisi` | `No file chosen` |
| fichier ajouté, liste | `ul aria-label="Attached files"` | idem |
| fichier ajouté, nom | `essai.txt` (`title="essai.txt"`) | idem |
| fichier ajouté, état | `Non enregistré` (`title` identique) | `Unsaved` |
| suppression | `button aria-label="Remove essai.txt" title="Remove essai.txt"` | idem |
| région live (`aria-live="assertive" aria-atomic="true"`) | `essai.txt attaché` | `essai.txt attached` |
| glisser (`dragenter`/`dragover` synthétiques) | `<p>Déposez vos fichiers ici</p>` | `<p>Drop your files here</p>` |

- Restent en anglais en français : `There is nothing attached.`, `Attach file`, `Attached files`, `Remove <nom>`.

## D9 — `galB`

| État | FR | EN |
|---|---|---|
| liste | `role="list" aria-label="Galerie"` | `aria-label="Gallery"` |
| ligne | `role="listitem"`, `aria-labelledby` → `Élément 2`, `aria-posinset="2" aria-setsize="30"` | `Item 2` |
| ligne choisie (chargement : 1 ; après clic : 3) | `Élément 3. Sélectionné.` | `Item 3. Selected.` |
| navigation au chargement | `button aria-label="Afficher les éléments suivants"` | `Show next items` |
| navigation après choix de la ligne 3 | `Afficher les éléments précédents`, `Afficher les éléments suivants` | `Show previous items`, `Show next items` |
| région live au chargement (`aria-live="polite" aria-atomic`, retirée aussitôt) | non établi | `Number of items in Gallery: 30 Showing items 1 to 3` |

- Le texte de la ligne (`Élément 3. Sélectionné.`) est aussi un nœud texte caché dans la ligne, cible de `aria-labelledby`.
- La ligne 3 choisie fait défiler la galerie (lignes 1 à 5 rendues) et fait apparaître le bouton « précédents ».

## D10 — `gridB`

| | FR | EN |
|---|---|---|
| grille | `role="grid" aria-label="Recherche de table" aria-rowcount="0" aria-colcount="1"` | `aria-label="Search table"` |
| case d'en-tête | `input type="checkbox"` dans `role="gridcell"`, sans nom ni `title` | idem |
| régions d'état | deux `role="status"` (`aria-live="polite"`), vides | idem |

- Aucun en-tête de colonne, aucune invite de recherche, aucun texte d'état au chargement.

## D11 — `lblNombre`, français

`text=1234.5` : le DOM rend `1234.5` en français (et en anglais), alors que `lblNombre.Text` lu en formule vaut `1234,5`.

## Formats (hors fiche)

Labels de `LangueEN`, DOM, comparés à [rapport-langue-anglais.md](rapport-langue-anglais.md#d-valeurs-converties) :

| | FR ici (`fr-FR`) | FR rapport (`fr`) | EN ici (`en`) | EN rapport (`en-US`) |
|---|---|---|---|---|
| `Language()` | `fr-FR` | `fr` | `en` | `en-US` |
| `lblDate` | `01/01/2026` | `1 janvier 2026` | `January 1, 2026` | `1/1/2026` |
| `lblDateHeure` | `01/01/2026 08:30` | `1 janvier 2026 8:30` | `January 1, 2026 8:30 AM` | `1/1/2026 8:30 AM` |
| `dpB` (champ) | `12/11/2026` | `12 novembre 2026` | `November 12, 2026` | `11/12/2026` |
| `dpVideB` (placeholder) | `31/12/2001` | `31 décembre 2001` | `December 31, 2001` | `12/31/2001` |

- Le format des dates dépend de la balise exacte, pas seulement de la langue : `fr-FR` et `fr` ne rendent pas la même chose, ni `en` et `en-US`.

## Annexe — JSON du script de la fiche

Une ligne par contrôle. Retirés : l'écran racine (agrégat des autres), les boutons et labels aux textes posés par l'app (`Requis`, `Soumettre`, `lblLigne`…), les sous-contrôles de la carte qui répètent `frmNom`.

### `LangueEN`, après « Soumettre », FR

```json
{"control":"lblLang","texts":["text=Language=fr-FR"]}
{"control":"lblNombre","texts":["text=1234.5"]}
{"control":"lblDate","texts":["text=01/01/2026"]}
{"control":"lblDateHeure","texts":["text=01/01/2026 08:30"]}
{"control":"lblDateHeurePM","texts":["text=01/01/2026 14:05"]}
{"control":"lblMois","texts":["text=janvier,février,mars,avril,mai,juin,juillet,août,septembre,octobre,novembre,décembre"]}
{"control":"dtSansDonnees","texts":["text=We didn't find any data to show at this time","text=Cette table n'est connectée à aucunes données"]}
{"control":"dtVide","texts":["text=We didn't find any data to show at this time","text=Aucun élément à afficher"]}
{"control":"frmSansItem","texts":["text=Obtention de vos données..."]}
{"control":"frmChargement","texts":["text=Obtention de vos données..."]}
{"control":"frmNom","texts":["text=*","text=Nom","aria-label=Nom","text=Nom est obligatoire."]}
{"control":"ErrorMessage3","texts":["text=Nom est obligatoire."]}
{"control":"galA_2","texts":["aria-label=Galerie","text=Élément 1. Sélectionné.","text=1","text=Élément 2","text=2","text=Élément 3","text=3","aria-label=Afficher les éléments suivants"]}
{"control":"gridA","texts":["aria-label=Recherche de table"]}
{"control":"lblFormErr","texts":["text=FormErr=Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Nom ». Veuillez la corriger et réessayer."]}
{"control":"attA","texts":["text=There is nothing attached.","text=Attach file","aria-label=Attach file","title= "]}
{"control":"cmbA","texts":["text=Find items","text=Ouvrez la fenêtre contextuelle pour sélectionner des éléments."]}
{"control":"dpA","texts":["aria-label=12/11/2026. Ouvrir le calendrier pour sélectionner une date"]}
{"control":"dpVide","texts":["placeholder=31/12/2001","aria-label=Ouvrir le calendrier pour sélectionner une date"]}
```

### `LangueEN`, après « Soumettre », EN

```json
{"control":"lblLang","texts":["text=Language=en"]}
{"control":"lblNombre","texts":["text=1234.5"]}
{"control":"lblDate","texts":["text=January 1, 2026"]}
{"control":"lblDateHeure","texts":["text=January 1, 2026 8:30 AM"]}
{"control":"lblDateHeurePM","texts":["text=January 1, 2026 2:05 PM"]}
{"control":"lblMois","texts":["text=January,February,March,April,May,June,July,August,September,October,November,December"]}
{"control":"dtSansDonnees","texts":["text=We didn't find any data to show at this time","text=This table isn't connected to any data"]}
{"control":"dtVide","texts":["text=We didn't find any data to show at this time","text=No items to display"]}
{"control":"frmSansItem","texts":["text=Getting your data ..."]}
{"control":"frmChargement","texts":["text=Getting your data ..."]}
{"control":"frmNom","texts":["text=*","text=Nom","aria-label=Nom","text=Nom is required."]}
{"control":"ErrorMessage3","texts":["text=Nom is required."]}
{"control":"galA_2","texts":["aria-label=Gallery","text=Item 1. Selected.","text=1","text=Item 2","text=2","text=Item 3","text=3","aria-label=Show next items"]}
{"control":"gridA","texts":["aria-label=Search table"]}
{"control":"lblFormErr","texts":["text=FormErr=An entry is required or has an invalid value. Field(s) with problems: 'Nom'. Please correct and try again."]}
{"control":"attA","texts":["text=There is nothing attached.","text=Attach file","aria-label=Attach file","title= "]}
{"control":"cmbA","texts":["text=Find items","text=Open popup to select items."]}
{"control":"dpA","texts":["aria-label=11/12/2026. Open calendar to select a date"]}
{"control":"dpVide","texts":["placeholder=December 31, 2001","aria-label=Open calendar to select a date"]}
```

### `LangueEN2`, au chargement, FR

```json
{"control":"cmbB","texts":["text=Find items","text=Ouvrez la fenêtre contextuelle pour sélectionner des éléments."]}
{"control":"dpB","texts":["aria-label=12/11/2026. Ouvrir le calendrier pour sélectionner une date"]}
{"control":"dpVideB","texts":["placeholder=31/12/2001","aria-label=Ouvrir le calendrier pour sélectionner une date"]}
{"control":"attB","texts":["text=There is nothing attached.","text=Attach file","aria-label=Attach file","title= "]}
{"control":"galB_1","texts":["aria-label=Galerie","text=Élément 1. Sélectionné.","text=1","text=Élément 2","text=2","text=Élément 3","text=3","aria-label=Afficher les éléments suivants"]}
{"control":"gridB","texts":["aria-label=Recherche de table"]}
```

### `LangueEN2`, au chargement, EN

```json
{"control":"cmbB","texts":["text=Find items","text=Open popup to select items."]}
{"control":"dpB","texts":["aria-label=11/12/2026. Open calendar to select a date"]}
{"control":"dpVideB","texts":["placeholder=December 31, 2001","aria-label=Open calendar to select a date"]}
{"control":"attB","texts":["text=There is nothing attached.","text=Attach file","aria-label=Attach file","title= "]}
{"control":"galB_1","texts":["aria-label=Gallery","text=Item 1. Selected.","text=1","text=Item 2","text=2","text=Item 3","text=3","aria-label=Show next items"]}
{"control":"gridB","texts":["aria-label=Search table"]}
```

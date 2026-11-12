# Relevés Power Apps Studio

- **Date** : 2026-11-12
- **Environnement** : gd-dev « Développement » (`https://dev-gd.crm12.dynamics.com`)
- **App** : « Relevés » (canvas, tablette 1366×768, fr-FR), un écran par lot ; « Contrôles et thèmes modernes » désactivé (Paramètres → Mises à jour), sauf mention contraire
- **Lecture** : bouton `Copy(JSON(…))` en aperçu Studio, puis lecture du presse-papiers ; YAML lu par clic droit sur l'écran → Copier
- **Collage** : YAML écrit dans le presse-papiers, puis clic droit sur le canevas, Échap, clic, `Ctrl+V`

Verdicts : ✅ confirmée · ❌ contredite · ➕ comportement nouveau · ⛔ non relevé

## Thèmes classiques : défauts omis du YAML

Écran `Screen3`. Contrôles posés sans `Size` ni `FontWeight` :

```yaml
- lblT:
    Control: Label
    Properties:
      Text: ="Label sans Size"
      X: =40
      Y: =40
- btnT:
    Control: Classic/Button
    Properties:
      X: =40
      Y: =120
- tiT:
    Control: Classic/TextInput
    Properties:
      X: =40
      Y: =200
- btnCopyT:
    Control: Classic/Button
    Properties:
      Text: ="Copier"
      OnSelect: |-
        =Copy(JSON({lblSize: lblT.Size, lblFW: Text(lblT.FontWeight), lblFont: lblT.Font, lblColor: lblT.Color, btnSize: btnT.Size, btnFW: Text(btnT.FontWeight), btnFont: btnT.Font, btnFill: btnT.Fill, tiSize: tiT.Size, tiFW: Text(tiT.FontWeight), tiFont: tiT.Font}))
      X: =40
      Y: =300
```

Studio enregistre `Label@2.5.1`, `Classic/Button@2.2.0` et `Classic/TextInput@2.3.2`.

### Valeurs au player

| Propriété | Thème moderne `OrLibre` (personnalisé, Primary `#796618`) | Thème classique Rouge |
|---|---|---|
| `Label.Size` | **13** | **13** |
| `Label.FontWeight` | `normal` | `normal` |
| `Label.Font` | `'Segoe UI', 'Open Sans', sans-serif` | `'Open Sans', sans-serif` |
| `Label.Color` | `#000000ff` | `#000000ff` |
| `Classic/Button.Size` | **15** | **15** |
| `Classic/Button.FontWeight` | `600` | `600` |
| `Classic/Button.Fill` | `#796618ff` | `#a4262cff` |
| `Classic/TextInput.Size` | **13** | **13** |
| `Classic/TextInput.FontWeight` | `normal` | `normal` |

Sous le thème moderne, les contrôles n'ont dans le YAML que `Text`, `X`, `Y` (et `OnSelect`) : `Fill` et `Font` viennent d'`App.Theme`.

### YAML écrit par Studio

| Situation | Propriétés de style écrites |
|---|---|
| Application du thème classique Rouge sur les contrôles existants | `Label` : `BorderColor`, `Font` ; `Classic/Button` : `BorderColor`, `Color`, `DisabledBorderColor`, `Fill`, `Font`, `Hover*`, `Pressed*`… **jamais `Size` ni `FontWeight`** |
| `Label`, `Button`, `TextInput` insérés par le menu Insérer sous le thème Rouge | couleurs et `Font: =Font.'Open Sans'`, `X`, `Y` ; **ni `Size`, ni `FontWeight`, ni `Text`** |

### Verdicts

| Hypothèse | Verdict |
|---|---|
| `Label.Size` omis vaut 21 (catalogue) | ❌ vaut **13**, sous thème moderne comme sous thème classique |
| `Label.Size` omis vaut 13 parce que le style du thème classique le dit | ➕ 13 aussi sous thème moderne : la valeur ne dépend pas du thème |
| `Classic/Button.Size` omis vaut 24 (catalogue) | ❌ vaut **15**, `FontWeight` vaut `600` (semi-gras) |
| `Classic/TextInput.Size` omis vaut 21 (catalogue) | ❌ vaut **13** |
| Studio écrit `Size` à l'insertion ou à l'application d'un thème classique | ❌ jamais |

## Délégation d'un filtre sur une relation N-N

Écran `Screen4`, sources `Essais pp` et `Contacts` (Dataverse, gd-dev), relation N-N `Contacts` côté Essais pp. Messages lus dans le vérificateur d'application (Formules → détail).

### Formules du relevé

`Nom` n'existe pas dans Contacts (« Le nom n'est pas valide ») : les variantes avec la colonne de nom passent par le nom logique `lastname`, que Studio accepte (voir `d2`).

| Contrôle | Formule | Résultat dans Studio |
|---|---|---|
| `galNN1.Items` | `Filter('Essais pp', CountRows(Contacts) > 0)` | ❌ erreur « La colonne spécifiée n'est pas accessible dans ce contexte. » + « La fonction 'CountRows' contient des arguments non valides. » |
| `galNN2.Items` | `Filter('Essais pp', !IsEmpty(Contacts))` | ❌ erreur « La colonne spécifiée n'est pas accessible dans ce contexte. » |
| `lblNN3b.Text` | `CountRows(Filter('Essais pp', "Anne" in Contacts.lastname))` | ❌ erreur « La colonne spécifiée n'est pas accessible dans ce contexte. » + « L'opérateur « . » ne peut pas être utilisé sur les valeurs Error. » ; **plus** un avertissement de délégation |
| `lblNN4b.Text` | `CountRows(Filter('Essais pp', LookUp(Contacts, lastname = "Anne") <> Blank()))` | ❌ erreur « La colonne spécifiée n'est pas accessible dans ce contexte. », « La fonction 'LookUp' contient des arguments non valides. », « Le nom n'est pas valide. « lastname »… », 2 × « Types incompatibles pour la comparaison » |
| `lblNN5.Text` | `CountIf('Essais pp', CountRows(Contacts) > 0)` | ❌ erreur |
| `lblNNb.Text` | `CountRows(Filter('Essais pp' As e, CountRows(e.Contacts) > 0))` | ❌ erreur « La colonne spécifiée n'est pas accessible dans ce contexte. » |
| `lblNNc.Text` | `CountRows(Filter(AddColumns('Essais pp', nb, CountRows(Contacts)), nb > 0))` | ❌ même erreur |
| `lblNNe.Text` | `CountRows(Filter(Contacts, CountRows('Essais pp') > 0))` (autre côté) | ❌ même erreur |
| `lblNNf.Text` | `CountRows(ForAll('Essais pp' As e, If(CountRows(e.Contacts) > 0, e)))` | ❌ même erreur |
| `btnNNcol.OnSelect` | `ClearCollect(colE, 'Essais pp'); Set(nnCol, CountRows(Filter(colE, CountRows(Contacts) > 0)))` | ❌ même erreur sur la collection |

Formules acceptées, pour comparaison :

| Contrôle | Formule | Résultat |
|---|---|---|
| `lblNNa.Text` | `"a=" & CountRows(First('Essais pp').Contacts)` | `a=2`, avec un avertissement de délégation |
| `lblNNd2.Text` | `"d2=" & Concat(First('Essais pp').Contacts, lastname, ",")` | `d2=Grondin,lasso` |
| `galNN6` (`Items: ='Essais pp'`), label du modèle | `ThisItem.Libellé & " : " & CountRows(ThisItem.Contacts)` | lignes `… : 2`, `Racine : 0`, `Avec Id : 0` ; avertissement de la galerie lu dans la barre de formule (`Text` du label du modèle, sur `ThisItem`) : « Cette formule utilise une portée, ce qui n'est pas actuellement pris en charge pour une évaluation » : limite de l'aperçu de valeur de la barre de formule hors contexte de galerie, pas une erreur de formule (la formule s'exécute en aperçu) |

### Verdict

| Hypothèse | Verdict |
|---|---|
| Le player délègue la condition N-N (`$filter=…/any(…)`) ou l'évalue sur les 500 lignes en cache | ➕ ni l'un ni l'autre : **Studio refuse la formule à la compilation**. Une colonne N-N n'est pas accessible dans la portée de ligne d'une fonction de table (`Filter`, `CountIf`, `AddColumns`, `ForAll`, avec ou sans `As`), sur la source comme sur une collection copiée de la source, des deux côtés de la relation |
| Monitor : `$filter` avec `any` ou lecture de 500 lignes | ⛔ sans objet : aucune de ces formules ne s'exécute |
| La N-N reste lisible sur un enregistrement | ✅ `First(…).Contacts`, `ThisItem.Contacts` dans une galerie |

## Images : URL externes

Écran `Screen5`, aperçu Studio. Contrôles `Image` 300×300, `CalculateOriginalDimensions: =true`, réglage par défaut (`Fit`).

| Contrôle | `Image` |
|---|---|
| `imgOk` | `"https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png"` (PNG 800×600) |
| `imgBig` | `urlBig`, posé par le bouton Go : `"https://upload.wikimedia.org/wikipedia/commons/3/3f/Fronalpstock_big.jpg?r=" & Text(Rand())` (JPEG 10109×4542, paramètre pour éviter le cache) |
| `imgBad` | `"https://pp-releve.invalid/x.png"` (domaine injoignable) |

Le bouton Go vide `colImg`, pose `urlBig`, collecte un échantillon immédiat (`n = -1`) puis lance `tmrImg` (`Duration: =100`, `Repeat`), qui collecte un échantillon par tick jusqu'à 60. Lecture : `Copy(JSON({…, ticks: colImg}))`.

### Valeurs stables

| Mesure | `imgOk` (joignable, chargée) | `imgBad` (injoignable) |
|---|---|---|
| `OriginalWidth` / `OriginalHeight` | 800 / 600 | **0 / 0** |
| `DisplayedWidth` / `DisplayedHeight` | 300 / 225 | **0 / 0** |
| `EXIFOrientation` | 1 | **1** |
| `IsBlank(OriginalWidth)` | false | **false** |
| `IsBlank(DisplayedWidth)` / `IsBlank(EXIFOrientation)` | — | false / false |
| `IsError(OriginalWidth)` | — | false |

### Pendant le chargement (`imgBig`)

| Échantillon | `OriginalWidth` | `OriginalHeight` | `DisplayedWidth` | `EXIFOrientation` |
|---|---|---|---|---|
| `n = -1` (dans le même `OnSelect` que le changement d'URL) | 0 | 0 | 0 | 1 |
| ticks 1 à 14 (≈ 1,4 s) | 0 | 0 | 0 | 1 |
| tick 15 et suivants | 10109 | 4542 | 300 | 1 |

Les mesures passent de 0 à la valeur finale en un seul tick, sans valeur intermédiaire.

### Verdicts

| Hypothèse | Verdict |
|---|---|
| Mesures lues après la fin du téléchargement | ✅ la valeur finale n'apparaît qu'une fois l'image chargée |
| Pendant le chargement : blank | ❌ **0** (`Original*`, `Displayed*`), `EXIFOrientation` à **1** |
| URL injoignable : mesures blank | ❌ **0** partout, `EXIFOrientation` à **1**, ni blank ni erreur |
| Différence aperçu / player publié | ✅ aucune : au player publié, mêmes valeurs stables (`imgOk` 800/600/300/225/1, `imgBad` tout à 0, `EXIFOrientation` 1, ni blank ni erreur) et même passage 0 → valeur finale, au 13e tick au lieu du 15e |
| `ImagePositionOffsetX` | ➕ nom refusé par Studio (« Le nom n'est pas valide ») : la propriété n'existe pas sous ce nom |

## Images : colonne image Dataverse

Écran `Screen6`, aperçu Studio. Source `Projets pp`, colonne `pptst_photo` (`CanStoreFullImage` faux). Deux lignes `RS-photo` créées par le bouton :

```
Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "RS-photo", pptst_photo: imgPhSrc.Image})
```

`imgPhSrc.Image` = `"data:image/png;base64,…"` d'une PNG **300×100** (moitié rouge, moitié bleue).

Galerie `galPh` (`Filter('Projets pp', StartsWith(pptst_nom, "RS-"))`), dans le modèle : `imgPhV` (`Image: =ThisItem.pptst_photo`) et `imgPhF` (`Image: =ThisItem.pptst_photo.Full`), 300×180, `CalculateOriginalDimensions: =true`.

### Formes acceptées par Studio

| Formule | Résultat |
|---|---|
| `Patch(…, {pptst_photo: "data:image/png;base64,…"})` (texte) | ❌ « Le type de cet argument 'pptst_photo' ne correspond pas… » ; il faut une valeur image (`imgPhSrc.Image`) |
| `Text(ThisItem.pptst_photo)`, `Text(ThisItem.pptst_photo.Value)`, `Text(….Full)`, réunis dans une même formule | ❌ « La fonction 'Text' contient des arguments non valides » (forme fautive non isolée) |
| `JSON({v: ThisItem.pptst_photo, f: ThisItem.pptst_photo.Full, …})` | ❌ erreur |
| `JSON(First(galPh.AllItems).pptst_photo, JSONFormat.IgnoreBinaryData)` | ❌ erreur |
| `Label.Text: =First(galPh.AllItems).pptst_photo` | ❌ erreur |
| `"" & First(galPh.AllItems).pptst_photo` | ❌ erreur |
| `"" & First(galPh.AllItems).pptst_photo.Value` | ✅ |
| `"" & First(galPh.AllItems).pptst_photo.Full` | ✅ |

### Valeurs (aperçu Studio)

Lues par `Copy(JSON({vv: "" & First(galPh.AllItems).pptst_photo.Value, f: "" & First(galPh.AllItems).pptst_photo.Full, …}))` :

| Ligne | `.Value` | `.Full` |
|---|---|---|
| 1re | `appres://blobmanager/4b29ae81eacc49b794dd2d4b46a8f152/7` | `appres://datasources/Projets%20pp/table/pptst_ppprojet/rows/2322128a-95de-f111-84e8-e4fade0ee2e0/fileimageurl/http:%2F%2Ftemp.url/column/pptst_photo/resourceid/639300837319406700` |
| 2e | `appres://blobmanager/4b29ae81eacc49b794dd2d4b46a8f152/8` | `appres://datasources/Projets%20pp/table/pptst_ppprojet/rows/7056e79f-95de-f111-84e8-e4fade0ee2e0/fileimageurl/http:%2F%2Ftemp.url/column/pptst_photo/resourceid/639300837655211300` |

En réseau, Studio ne charge que deux `blob:https://authoring.…powerapps.com` (les miniatures).

### Mesures

| Contrôle | `OriginalWidth` | `OriginalHeight` | `DisplayedWidth` | `DisplayedHeight` | Rendu |
|---|---|---|---|---|---|
| `imgPhV` (`.pptst_photo`) | 100 | 100 | 180 | 180 | miniature **carrée**, la PNG 300×100 recadrée au centre puis étirée (les deux moitiés visibles) |
| `imgPhF` (`.pptst_photo.Full`) | **0** | **0** | **0** | **0** | **rien** |

### Player publié

Même écran, atteint par `Navigate(Screen6)` depuis `Screen8`.

| Mesure | 1re ligne | 2e ligne |
|---|---|---|
| `"" & ….pptst_photo.Value` | `appres://blobmanager/1f3e7e702cb94817bb2216c7719a2893/1` | `appres://blobmanager/1f3e7e702cb94817bb2216c7719a2893/2` |
| `"" & ….pptst_photo.Full` | identique à l'aperçu (`appres://datasources/Projets%20pp/table/pptst_ppprojet/rows/2322128a-…/fileimageurl/http:%2F%2Ftemp.url/column/pptst_photo/resourceid/639300837319406700`) | identique à l'aperçu |
| `imgPhV` Original W/H, Displayed W/H | **0 / 0**, 180 / 180 (relu après 5 s : inchangé) | 100 / 100, 180 / 180 |
| `imgPhF` | 0 / 0, 0 / 0, rien affiché | 0 / 0, 0 / 0, rien affiché |

La miniature de la 1re ligne est affichée, mais ses `Original*` restent à 0 ; la 2e ligne donne 100×100 comme l'aperçu. Pas de requête `Image/download.aspx` vue dans l'onglet du player (seule une requête `data:`).

### Verdicts

| Hypothèse | Verdict |
|---|---|
| `Full` d'une colonne sans format réel affiche la miniature | ❌ n'affiche **rien**, mesures à 0, sans erreur |
| `Full` = `Image/download.aspx?…&Full=true` | ❌ en aperçu comme au player publié : `appres://datasources/<source>/table/<entité>/rows/<id>/fileimageurl/http:%2F%2Ftemp.url/column/<colonne>/resourceid/<n>` |
| `Value` = miniature | ✅ `appres://blobmanager/<id>/<n>`, 100×100 pour une image 300×100 |
| La valeur se lit en texte | ➕ seulement `.Value` et `.Full` par concaténation (`"" & …`) ; `Text()`, `JSON()` et la colonne nue sont refusés |

## Patch d'une ligne recréée, lookup vidé

Écran `Screen7`, aperçu Studio, Monitor (Surveillance en direct) ouvert depuis le vérificateur d'application. Tables `Projets pp` et `Tâches pp` (lookup `Projet` → `_pptst_projet_value`).

| Bouton | `OnSelect` |
|---|---|
| `btnLk1` | `Set(gP, Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "RS-lk"})); Set(gT, Patch('Tâches pp', Defaults('Tâches pp'), {Titre: "RS-lk", Projet: gP}))` |
| `btnLk2` | `Remove('Tâches pp', gT)` |
| `btnLk3` | `Set(gR, IfError(Patch('Tâches pp', gT, {Titre: "RS-lk-2", Projet: Blank()}), Set(gErr, JSON(FirstError, JSONFormat.IgnoreUnsupportedTypes)); Blank())); Set(gErrs, CountRows(Errors('Tâches pp')))` |
| `btnLk4` | `Copy(JSON({gErr: gErr, nErrs: gErrs, rIsBlank: IsBlank(gR), found: CountRows(Filter('Tâches pp', Titre = "RS-lk-2")), projetBlank: IsBlank(LookUp('Tâches pp', Titre = "RS-lk-2").Projet), sameId: LookUp('Tâches pp', Titre = "RS-lk-2").'Tâche pp' = gT.'Tâche pp'}))` |
| `btnLk5` | `RemoveIf('Tâches pp', StartsWith(Titre, "RS-lk")); RemoveIf('Projets pp', pptst_nom = "RS-lk")` (nettoyage, fait) |

### Séquence 1 → 2 → 3 : `Patch` sur la ligne supprimée

Monitor, événements de `btnLk3.OnSelect` : `Select` → `DataOperation patchExistingRow` → **un seul** `Network patchRow`, statut **201 Created**.

```json
{
  "url": "https://dev-gd.crm12.dynamics.com/api/data/v9.0/pptst_pptaches%28c7b62f4e-96de-f111-84e8-e4fade0ee2e0%29",
  "method": "PATCH",
  "headers": {
    "Accept": "application/json",
    "Prefer": "odata.continue-on-error",
    "AutoDisassociate": true,
    "Content-Type": "multipart/mixed; boundary=batch_…"
  },
  "body": {
    "_pptst_projet_value": null,
    "pptst_titre": "RS-lk-2"
  }
}
```

(en-têtes `x-ms-*`, `Request-Id`, `Client-Session-Id`, `Accept-Language: fr`, `Cache-Control: no-cache, no-store` omis)

Résultat (`btnLk4`) : `{"found":1,"gErr":null,"nErrs":0,"projetBlank":true,"rIsBlank":false,"sameId":true}` : la ligne est recréée avec **le même id**, `Projet` vide, sans erreur.

### Comparaison : même `Patch` relancé, la ligne existant cette fois

Un seul `patchRow`, statut **200**, corps réduit à la colonne qui change : `{"_pptst_projet_value": null}` (`pptst_titre` déjà à `RS-lk-2` n'est pas renvoyé). Mêmes en-têtes, dont `AutoDisassociate: true`.

### Verdicts

| Hypothèse | Verdict |
|---|---|
| Un seul `PATCH` | ✅ |
| Lookup vidé par `…@odata.bind: null` | ❌ par **`"_<lookup>_value": null`** (nom de la propriété de valeur), avec l'en-tête **`AutoDisassociate: true`** |
| `PATCH` puis `DELETE …/$ref` (comme le runtime) | ❌ aucun `DELETE` |
| Ligne supprimée : recréée par l'upsert | ✅ 201 Created, même id, sans erreur ni entrée dans `Errors()` |
| Champs envoyés | ➕ seulement les colonnes qui diffèrent de l'enregistrement connu (le titre inchangé n'est pas renvoyé) |

## Relations N-N au niveau formule

Écran `Screen8` (écran de démarrage), **player publié** (`https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/ce1172ca-98be-42b4-a415-cf4c7c87a618`), puis le même scénario en aperçu Studio avec Monitor.

| Bouton | `OnSelect` |
|---|---|
| `btnRr0` | `Set(gE, First('Essais pp')); Set(gC, First(gE.Contacts)); Set(gN0, CountRows(gE.Contacts))` |
| `btnRrA` | `Set(vA, IfError(Relate(gE.Contacts, gC); "ok", "ERR kind=" & Text(FirstError.Kind) & " msg=" & FirstError.Message)); Set(vAn, CountRows(Errors('Essais pp')))` |
| `btnRrB` | idem avec `Unrelate(gE.Contacts, gC)` → `vB`, `vBn` (lien présent : suppression valide) |
| `btnRrC` | idem avec `Unrelate(gE.Contacts, gC)` → `vC`, `vCn` (lien désormais absent) |
| `btnRrD` | idem avec `Relate(gE.Contacts, gC)` → `vD`, `vDn` (restaure le lien) |
| `btnRrA2` / `btnRrC2` | `Relate(gE.Contacts, gC)` / `Unrelate(gE.Contacts, gC)` nus, sans `IfError` |
| `btnRrE` | `Set(gErrT, JSON(Errors('Essais pp'), JSONFormat.IgnoreUnsupportedTypes))` |
| `btnRrCopy` | `Copy(JSON({e: gE.Libellé, c: gC.lastname, n0: gN0, n: CountRows(LookUp('Essais pp', 'Essai pp' = gE.'Essai pp').Contacts), vA: vA, vAn: vAn, …, errT: gErrT}))` |

Essai `Enfant`, contact `Grondin`, 2 contacts liés au départ.

### Player publié

Séquence 0 → A → A2 → B → C → C2 → D → E :

```json
{"c":"Grondin","e":"Enfant","errT":"[]","n":2,"n0":2,"vA":"ok","vAn":0,"vB":"ok","vBn":0,"vC":"ok","vCn":0,"vD":"ok","vDn":0}
```

Lecture intermédiaire après B et C : `n = 1`.

| Cas | `IfError` déclenché ? | `Errors('Essais pp')` | Bandeau d'erreur au player | Réseau (onglet du player) |
|---|---|---|---|---|
| `Relate` d'une association déjà présente (A, A2) | non (`"ok"`) | 0 ligne | aucun | — |
| `Unrelate` d'une association absente (C, C2) | non (`"ok"`) | 0 ligne | aucun | un `POST https://dev-gd.crm12.dynamics.com/api/data/v9.0/$batch`, statut 200 |
| `Relate` qui restaure (D) | non | 0 ligne | — | un `POST …/$batch`, statut 200 |

### Aperçu Studio + Monitor

Même séquence (0 → A2 → B → C2 → D) : résultat final identique (`n = 2`, `vB`, `vD` à `"ok"`).

| Action | Événements Monitor |
|---|---|
| `Relate` d'un lien présent (A2) | `Network relate`, **statut 200** ; requête `POST https://dev-gd.crm12.dynamics.com/api/data/v9.0/pptst_ppessais(<id>)/pptst_ppessai_contact/$ref`, corps `{"@odata.id": "https://dev-gd.crm12.dynamics.com/api/data/v9.0/contacts(<id>)"}`, en-tête `Prefer: odata.continue-on-error`, `Content-Type: multipart/mixed` |
| `Unrelate` valide (B) | **aucun** événement `unrelate` : seulement `Select` puis les `getRows` / `getNavigatedRowInTableRow` de rafraîchissement |
| `Unrelate` d'un lien absent (C2) | idem, aucun événement d'écriture |
| `Relate` qui restaure (D) | `Network relate`, statut 200 |

Un événement `Function / Erreur` sans contrôle ni formule (`controlName`, `formulaData.script` vides) apparaît en fin de journal, sans lien établi avec ces actions.

### Verdicts

| Hypothèse | Verdict |
|---|---|
| `Relate` d'une association déjà présente → erreur | ❌ aucune : `IfError` non déclenché, `Errors()` vide, pas de bandeau ; Dataverse répond 200 au `POST …/$ref` |
| `Unrelate` d'une association absente → erreur | ❌ aucune, au player comme en aperçu ; le player envoie quand même un `$batch` (200) |
| Monitor trace `Unrelate` | ➕ non : seules les écritures `relate` apparaissent |

## Tailles d'écran : sous `MinScreenWidth`

Player publié, Chrome maximisé : fenêtre 1401×900, iframe `#fullscreen-app-host` 1401×852, `devicePixelRatio` 1. Le redimensionnement de la fenêtre à 300 px n'a pas pris (fenêtre maximisée) ; l'émulation DevTools n'est pas pilotable. La fenêtre plus étroite que `MinScreenWidth` est obtenue autrement : `App.MinScreenWidth = 1600`, `App.MinScreenHeight = 1000`, au-dessus de la taille de l'iframe.

Paramètres → Affichage → Disposition de l'application : **Réactif** En **Fixe** (la disposition de l'app aujourd'hui), mesuré en **aperçu Studio** (pas au player publié), avec le même bouton `btnSz` : `MinScreen` 320/320 → `App.Width/Height` **1366×768**, `Screen8` **1366×768**, `DesignWidth/Height` 1366×768, `Size` 4 ; `MinScreenWidth = 1600`, `MinScreenHeight = 1000` → `Screen8` **1600×1000** (= les minimums), `App.Width/Height` **restent 1366×768**, `DesignWidth/Height` 1366×768, `Size` 4, barre de défilement verticale dans l'aperçu : **`MinScreen*` joue aussi en Fixe** sur la taille de l'écran, pas sur `App.Width`. Valeurs remises à 320/320 ensuite. Le rendu en Fixe au player publié (mise à l'échelle) reste ⛔.

Contrôles sur `Screen8` :

```yaml
- btnSz:
    Control: Classic/Button
    Properties:
      OnSelect: |-
        =Copy(JSON({appW: App.Width, appH: App.Height, minW: App.MinScreenWidth, minH: App.MinScreenHeight, dW: App.DesignWidth, dH: App.DesignHeight, sW: Screen8.Width, sH: Screen8.Height, size: Screen8.Size}))
- rectRight:          # carré rouge collé au bord droit de l'écran
    Control: Rectangle
    Properties:
      X: =Screen8.Width - 40
      Width: =40
      Height: =40
- rectBottom:         # carré bleu collé au bord bas
    Control: Rectangle
    Properties:
      Y: =Screen8.Height - 40
      Width: =40
      Height: =40
```

| Mesure | `MinScreenWidth`/`Height` par défaut | `MinScreenWidth = 1600`, `MinScreenHeight = 1000` |
|---|---|---|
| `App.MinScreenWidth` / `MinScreenHeight` | 320 / 320 | 1600 / 1000 |
| `App.Width` / `App.Height` | **1400 / 851** (iframe 1401×852) | **1385 / 836** |
| `Screen8.Width` / `Screen8.Height` | 1400 / 851 | **1600 / 1000** |
| `App.DesignWidth` / `DesignHeight` | 1366 / 768 | 1366 / 768 |
| `Screen8.Size` | 4 | 4 |
| Rendu | carrés rouge et bleu visibles aux bords | **barres de défilement horizontale et verticale** dans l'app ; pas de mise à l'échelle (les boutons gardent leur taille) ; carrés hors de la vue initiale |
| Page hôte | — | `document.documentElement.scrollWidth` = 1401 : le défilement est dans l'iframe, pas sur la page |

### Verdicts

| Hypothèse | Verdict |
|---|---|
| Sous `MinScreenWidth` : défilement horizontal ou mise à l'échelle | ✅ **défilement**, horizontal et vertical (avec `MinScreenHeight`), sans mise à l'échelle |
| `Screen.Width` sous le minimum | ✅ vaut `MinScreenWidth` (1600) ; `Height` vaut `MinScreenHeight` (1000) |
| `App.Width` sous le minimum | ➕ largeur visible **moins les barres** : 1385 = 1400 − 15, 836 = 851 − 15 |
| `App.Width` sans minimum | ➕ 1400 pour une iframe de 1401 px (et 851 pour 852) |
| Fenêtre de 300 px par émulation DevTools | ⛔ non relevé (émulation non pilotable, redimensionnement sans effet) ; mesure faite par `MinScreen*` relevés |

## GroupContainer

Écran `Screen9`, aperçu Studio. Les mesures de rendu (rôle, nom accessible, tabulation, barres de défilement au pixel) sont dans [RELEVES-DOM.md](RELEVES-DOM.md).

### Défauts

**Insertion par le menu Insérer** (YAML écrit par Studio, `GroupContainer@1.5.0`) :

| Menu | `Variant` | Propriétés écrites |
|---|---|---|
| Conteneur | `ManualLayout` | `X`, `Y` seulement |
| Conteneur horizontal | `AutoLayout` | `LayoutDirection: =LayoutDirection.Horizontal`, **`LayoutAlignItems: =LayoutAlignItems.Center`**, `PaddingTop/Bottom/Left/Right: =8`, `X`, `Y` |
| Conteneur vertical | `AutoLayout` | `LayoutDirection: =LayoutDirection.Vertical`, **`LayoutAlignItems: =LayoutAlignItems.Center`**, `PaddingTop/Bottom/Left/Right: =8`, `X`, `Y` |
| Conteneur de grille (Aperçu) | `GridLayout` | `X`, `Y` seulement |

Volet Propriétés du conteneur de grille inséré : Écart 8, Débordement horizontal et vertical « Masquer », Lignes 2, Colonnes 4, Largeur minimale de colonne 0, Hauteur minimale de ligne 0, Taille 500×200, Remplissage 8/8/8/8.

**Valeurs lues sur des conteneurs collés sans ces propriétés** (`Copy(JSON(…))`) :

| Propriété | `ManualLayout` | `AutoLayout` (horizontal ou vertical) | `GridLayout` |
|---|---|---|---|
| `Width` / `Height` | 500 / 200 | — | 400 posé / 200 (Studio retire `Height: =200` du YAML collé : c'est le défaut) |
| `Fill` | `#00000000` | `#00000000` | — |
| `BorderColor` | `#000000ff` | — | — |
| `BorderThickness` | 0 | 0 | — |
| `RadiusTopLeft/TopRight/BottomLeft/BottomRight` | 4 / 4 / 4 / 4 | — | — |
| `DropShadow` | `light` | `light` | — |
| `Padding*` | 0 | 0 | **8** |
| `LayoutJustifyContent` | — | `flex-start` (`Text()` de l'énumération) | — |
| `LayoutAlignItems` | — | `flex-start` | — |
| `LayoutGap` | — | 0 | **8** |
| `LayoutWrap` | — | false | — |
| `LayoutOverflowX/Y` | — | `hidden` | — |
| `LayoutGridColumns` / `LayoutGridRows` | — | — | 4 / 2 |
| `LayoutGridColumnMinWidth` / `LayoutGridRowMinHeight` | — | — | 0 / 0 |

Enfant d'un conteneur auto : `FillPortions` 0, `LayoutMinWidth` **150**, `LayoutMinHeight` **100**, `AlignInContainer` `auto` (`Text()` de `SetByContainer`).

➕ Les défauts diffèrent selon la voie : inséré par le menu, un conteneur auto a `AlignItems` Center et un padding de 8 ; collé sans ces propriétés, il a Start et 0.

### Auto-layout : positions des enfants

Deux conteneurs pilotés par une variable `gcCfg` (toutes leurs propriétés de layout et celles des enfants sont `=gcCfg.…`) :

- `cH` : `LayoutDirection.Horizontal`, 400×100 ;
- `cV` : `LayoutDirection.Vertical`, 200×300 ;
- trois rectangles dans chacun, `h1`/`v1` 50×30, `h2`/`v2` 80×40, `h3`/`v3` 60×20.

Chaque ligne : bouton « Pas » (`Set(gcCfg, Index(cfgs, gcI))`), 3 s d'attente, bouton « Lire » (`Copy(… h1.X & "," & h1.Y & "," & h1.Width & "," & h1.Height …)`). Valeurs `X,Y,Width,Height` des trois enfants, relatives au conteneur ; quand seuls `X,Y` sont donnés, la taille est celle de la ligne de base. Sauf mention, `LayoutMinWidth` 150, `LayoutMinHeight` 100, `AlignInContainer` `SetByContainer`, gap 0, padding 0, `FillPortions` 0.

| Config | `cH` (h1 ; h2 ; h3) | `cV` (v1 ; v2 ; v3) |
|---|---|---|
| Start / Start (base) | 0,0,50,30 ; 50,0,80,40 ; 130,0,60,20 | 0,0,50,30 ; 0,30,80,40 ; 0,70,60,20 |
| JustifyContent Center | 105,0 ; 155,0 ; 235,0 | 0,105 ; 0,135 ; 0,175 |
| JustifyContent End | 210,0 ; 260,0 ; 340,0 | 0,210 ; 0,240 ; 0,280 |
| JustifyContent SpaceBetween | 0,0 ; 155,0 ; 340,0 | 0,0 ; 0,135 ; 0,280 |
| AlignItems Center | 0,35 ; 50,30 ; 130,40 | 75,0 ; 60,30 ; 70,70 |
| AlignItems End | 0,70 ; 50,60 ; 130,80 | 150,0 ; 120,30 ; 140,70 |
| AlignItems Stretch | 0,0,50,**100** ; 50,0,80,**100** ; 130,0,60,**100** | 0,0,**200**,30 ; 0,30,**200**,40 ; 0,70,**200**,20 |
| Gap 10, padding gauche et haut 5 | 5,5 ; 65,5 ; 155,5 | 5,5 ; 5,45 ; 5,95 |
| JustifyContent Center, gap 10 | 95,0 ; 155,0 ; 245,0 | 0,95 ; 0,135 ; 0,185 |
| FillPortions 0 / 1 / 0 | 0,0,50,30 ; 50,0,**290**,40 ; 340,0,60,20 | 0,0,50,30 ; 0,30,80,**250** ; 0,280,60,20 |
| idem, `LayoutMin*` 0 | identique | identique |
| FillPortions 1 / 2 / 0 | 0,0,**150**,30 ; 150,0,**190**,40 ; 340,0,60,20 | 0,0,50,**100** ; 0,100,80,**180** ; 0,280,60,20 |
| FillPortions 1 / 1 / 1 | 0,0,150,30 ; 150,0,150,40 ; 300,0,150,20 (total 450 > 400, déborde) | 0,0,50,100 ; 0,100,80,100 ; 0,200,60,100 |
| FillPortions 1 / 1 / 1, `LayoutMin*` 0 | 0,0,**133**,30 ; 133,0,133,40 ; 267,0,133,20 | 0,0,50,100 ; 0,100,80,100 ; 0,200,60,100 |
| AlignItems Stretch, `AlignInContainer` Start / Center / End | 0,0,50,30 ; 50,30,80,40 ; 130,80,60,20 | 0,0,50,30 ; 60,30,80,40 ; 140,70,60,20 |
| AlignItems Center, `AlignInContainer` Stretch / SetByContainer / Start | 0,0,50,**100** ; 50,30,80,40 ; 130,0,60,20 | 0,0,**200**,30 ; 60,30,80,40 ; 0,70,60,20 |
| Wrap, FillPortions 1 / 1 / 1 | 0,0,200,30 ; 200,0,200,40 ; **0,40,400**,20 | 0,0,50,100 ; 0,100,80,100 ; 0,200,60,100 |
| Wrap, FillPortions 0 | 0,0,50,30 ; 50,0,80,40 ; 130,0,60,20 | 0,0,50,30 ; 0,30,80,40 ; 0,70,60,20 |
| OverflowX/Y Scroll, FillPortions 1 / 1 / 1 | 0,0,150,30 ; 150,0,150,40 ; 300,0,150,20 ; **barre de défilement horizontale** visible dans `cH` | 0,0,50,100 ; 0,100,80,100 ; 0,200,60,100 |

Lecture :

- `FillPortions` 0 : l'enfant garde sa `Width`/`Height`, `LayoutMin*` ne joue pas.
- `FillPortions` > 0 : l'enfant prend une part de l'espace restant, au moins `LayoutMinWidth` (horizontal) ou `LayoutMinHeight` (vertical). Avec 1 / 2 / 0, h1 prend son minimum 150 (sa part de 340 serait 113) et h2 le reste, 190.
- Parts non entières : valeurs **arrondies** à l'entier (133 / 267).
- Dans l'axe transversal, un enfant à `FillPortions` > 0 garde sa taille (`h2` reste à 40 de haut).
- Wrap avec `FillPortions` : la 3e boîte passe à la ligne suivante, à `Y` = hauteur de la 1re ligne (40), et prend toute la largeur (400).

### `X`/`Y` d'un enfant lus en formule

✅ Valent la position calculée par le layout, relative au conteneur, padding compris (5,5 avec un padding de 5).

➕ **Mise à jour différée** : lus par un Timer (300 ms × 3 ticks après le changement de config), plusieurs lignes renvoyaient la position de la config précédente, avec la `Width` déjà à jour mais l'`X` encore ancien (exemple : `FillPortions` 1/1/1, `LayoutMin*` 0, lu 0,0,133 ; 150,0,133 ; 300,0,133). Lus 3 s après un clic, ils sont justes. Le tableau ci-dessus est fait de lectures manuelles.

### Débordement

| Réglage | Rendu (capture de l'aperçu) |
|---|---|
| `LayoutOverflowX: Hide`, enfants totalisant 450 dans 400 | rogné, pas de barre |
| `LayoutOverflowX: Scroll`, mêmes enfants | barre de défilement horizontale dans le conteneur |

### Grid

- Propriétés du conteneur : `LayoutGridColumns`, `LayoutGridRows`, `LayoutGridColumnMinWidth`, `LayoutGridRowMinHeight`, `LayoutGap`, `LayoutOverflowX/Y`, `Padding*`.
- Propriétés d'un enfant : `LayoutGridColumnStart`, `LayoutGridColumnEnd`, `LayoutGridRowStart`, `LayoutGridRowEnd`, `LayoutMinWidth`, `LayoutMaxWidth`, `LayoutMinHeight`, `LayoutMaxHeight` (pas de `FillPortions` ni d'`AlignInContainer`).
- Volet : « Position de la grille », Début/Fin de colonne, Début/Fin de ligne, vides par défaut.

Grille collée 400×200, défauts (4 colonnes, 2 lignes, gap 8, padding 8) :

| Enfant | Propriétés | `X`, `Y`, `Width`, `Height` |
|---|---|---|
| `gR1`, `gR2`, `gR3` (`Width: =50`, `Height: =30`, sans placement) | — | 8,8,90,88 ; 106,8,90,88 ; 204,8,90,88 |
| `gP1` | `ColumnStart 2`, `ColumnEnd 4`, `RowStart 2`, `RowEnd 3` | **106,104,188,88** |
| `gP2` (`Width: =50`, `Height: =30`) | sans placement | 8,8,90,88 |
| `gP3` | `ColumnStart 1`, `LayoutMaxWidth 40`, `LayoutMaxHeight 20` | 8,104,90,88 |

Lecture :

- Cellule : (400 − 2×8 − 3×8) / 4 = **90** de large, (200 − 2×8 − 8) / 2 = **88** de haut.
- `Width`/`Height` de l'enfant sont ignorées : il remplit sa cellule.
- Placement automatique ligne par ligne.
- `ColumnEnd` est exclusif : 2 → 4 couvre les colonnes 2 et 3, soit 2×90 + 8 = 188.
- `gP3`, avec `ColumnStart` seul, va dans la première ligne libre de la colonne 1 (ligne 2).
- `LayoutMaxWidth`/`LayoutMaxHeight` sont sans effet sur les valeurs lues.
- Lire `gP2.LayoutMaxWidth` ou `LayoutMinWidth` dans un `JSON()` a fait échouer la formule (non isolé).

### Verdicts

| Mesure | Verdict |
|---|---|
| Défauts d'un conteneur inséré | ➕ voir tables ; manuel : rien d'écrit ; auto : AlignItems Center + padding 8 ; grille : rien d'écrit, défauts 4×2, gap 8, padding 8 |
| Positions de l'auto-layout | ✅ conformes au modèle flexbox, `SpaceBetween` compris ; arrondi entier des parts |
| `X`/`Y` d'un enfant en formule = position calculée | ✅, avec une mise à jour différée après changement |
| Débordement | ✅ Hide rogne, Scroll affiche une barre |
| Grid | ➕ voir table |
| Accessibilité | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## Gallery

Écran `Screen10`, aperçu Studio. Look, rôles ARIA et hauteur rendue des lignes : [RELEVES-DOM.md](RELEVES-DOM.md).

### Défauts

**Insertion par le menu** (`Gallery@2.15.0`), YAML écrit :

| Menu | `Variant` | Propriétés de la galerie écrites | Modèle |
|---|---|---|---|
| Galerie verticale | `BrowseLayout_Vertical_TwoTextOneImageVariant_ver5.0` | `BorderColor`, `X`, `Y` | `Image1`, `Title1`, `Subtitle1`, `NextArrow1` (`Icon.ChevronRight`), `Separator1`, `Rectangle1` (barre de sélection, `Visible: =ThisItem.IsSelected`) |
| Galerie horizontale | `BrowseLayout_Horizontal_TwoTextOneImageVariant_ver5.0` | `BorderColor`, `X`, `Y` | `Image2`, `Title2`, `Subtitle2` |
| Galerie à hauteur flexible | `BrowseLayout_Flexible_SocialFeed_ver5.0` | `BorderColor`, `X`, `Y` | `ProfileImage1`, `Title3`, `Image3`, `Body1` (`AutoHeight: =true`) |

`Items` vaut `CustomGallerySample` (barre de formule). Volet Propriétés de la galerie verticale insérée :

| Propriété (volet) | Valeur |
|---|---|
| Taille | 640 × 575 |
| Nombre d'éléments par ligne (`WrapCount`) | 1 |
| Taille du modèle (`TemplateSize`) | 104 |
| Marge intérieure du modèle (`TemplatePadding`) | 0 |
| Afficher la barre de défilement (`ShowScrollbar`) | activé |
| Afficher la navigation (`ShowNavigation`) | désactivé |
| Étape de navigation (`NavigationStep`) | 1 |
| Transition | Aucun |

Les contrôles du modèle inséré portent `OnSelect: =Select(Parent)` et `FontWeight: =If(ThisItem.IsSelected, FontWeight.Semibold, FontWeight.Normal)` ; le YAML complet est en annexe.

**Galeries collées sans ces propriétés** (`Variant: Vertical` 300×400, `Horizontal` 400×190, `BrowseLayout_Flexible_SocialFeed_ver5.0` 320×400), lues par un label par propriété (`"nom=" & <propriété>`) :

| Propriété | Verticale | Horizontale | Flexible |
|---|---|---|---|
| `TemplatePadding` | **5** | **5** | — |
| `TemplateHeight` | **280** | 180 (= 190 − 2×5) | **340** |
| `TemplateWidth` | 290 (= 300 − 2×5) | **320** | — |
| `TemplateSize`, `ShowScrollbar`, `ShowNavigation`, `NavigationStep`, `Transition`, `WrapCount` | ➕ **illisibles en formule** : le label qui les lit reste vide (erreur), pour les trois variantes | | |

### Hauteur variable

Galerie `galF` (flexible), `Items: =AddColumns(Sequence(4), txt, Concat(Sequence(Value * 12), "mot ", ""))`. Dans le modèle : `lblF` (`AutoHeight: =true`, `Width: =280`) et `btnF` (`Y: =lblF.Y + lblF.Height`), dont l'`OnSelect` collecte `lblF.Height`, `Parent.TemplateHeight` et `Self.Y`.

| Ligne | Mots | `lblF.Height` | `Parent.TemplateHeight` | `btnF.Y` | Écart vertical rendu jusqu'à la ligne suivante (capture, px d'app) |
|---|---|---|---|---|---|
| 1 | 12 | 52 | 340 | 52 | ≈ 122 |
| 2 | 24 | 93 | 340 | 93 | ≈ 163 |
| 3 | 36 | 135 | 340 | 135 | — |

✅ La ligne prend la hauteur de son contenu (`AutoHeight` du label). `TemplateHeight` reste la valeur nominale (340) pour chaque ligne. Le rendu dépasse le bas du contenu (label + bouton de 24) d'environ 46 px : mesure exacte dans le DOM.

### Sélection

`galA` : `Items: =AddColumns(Sequence(Coalesce(gN, 50)), t, "Ligne " & Value)`, `OnSelect: =Collect(colEv, {s: "gal", v: galA.Selected.Value})`. Dans le modèle, un label `lblA` (sans `OnSelect`) et un bouton `btnA` (`OnSelect: =Collect(colEv, {s: "child", v: ThisItem.Value, sel: galA.Selected.Value})`).

| Action | `galA.Selected.Value` | Évènements collectés |
|---|---|---|
| Chargement | **1** (`IsBlank(Selected)` false) | — |
| Clic sur le label de la ligne 2 | 2 | **aucun** : l'`OnSelect` de la galerie ne part pas |
| Clic sur le bouton de la ligne 1 | 1 | `child:1/1` : l'`OnSelect` de l'enfant tourne avec `Selected` **déjà** sur sa ligne ; celui de la galerie ne part pas |
| Clic sur une zone vide de la ligne 2 | 2 | `gal:2` |
| `Items` 50 → 40 (ligne 2 sélectionnée, toujours présente) | **1** | — |
| Ligne 3 sélectionnée, `Items` 50 → 40 | **1** | — |
| Clic sur le bouton d'une ligne de la galerie flexible (ligne 3) | `galF.Selected.Value` = 3 | — |

`Default` : `galB` (`Default: =First(Filter(AddColumns(Sequence(50), t, "Ligne " & Value), Value = 5))`) donne `Selected.Value` = **5** au chargement et s'affiche **défilée jusqu'à la ligne 5** (`VisibleIndex` 5).

### Défilement, `AllItems`, `AllItemsCount`, `VisibleIndex`

| État | `AllItemsCount` | `CountRows(AllItems)` | `VisibleIndex` |
|---|---|---|---|
| Chargement, 50 lignes | 50 | 50 | 1 |
| Après 5 crans de molette (lignes 3 et 4 visibles, la 2 coupée en haut) | 10 (`Items` passés à 10) | — | **2** |
| `Items` 10 → 50 après ce défilement | 50 | — | **2** : ➕ la position de défilement est **conservée**, pas de retour en haut |
| `Items` 50 → 40 | 40 | — | 2 |

- `VisibleIndex` = index de la première ligne au moins partiellement visible.
- Le défilement ne change pas `Selected`.

`CountRows('Essais pp')`, `CountRows(Contacts)`, `CountRows('Projets pp')`, `CountRows('Tâches pp')` lus dans un bouton de cet écran : **0** pour les quatre. Refait dans `Screen20` (aperçu) avec une ligne `RS-cnt` créée puis supprimée : `CountRows('Tâches pp')` reste **0** alors que `CountRows(Filter('Tâches pp', StartsWith(Titre, "RS-cnt")))` donne **1** après création (0 avant et après suppression). Monitor : `CountRows('Tâches pp')` envoie `GET …/api/data/v9.0/RetrieveTotalRecordCount(EntityNames=["pptst_pptache"])` (opération `getScalarResult`) et la réponse est `EntityRecordCountCollection.Values: [0]` alors que la ligne existe ; le `CountRows(Filter(…))` part dans une 2e requête `getScalarResult`. Microsoft Learn : `RetrieveTotalRecordCount` renvoie un instantané de moins de 24 h, et `CountRows(<source>)` sans filtre sur Dataverse lit ce compteur en cache, donc pas exact ; contournement `CountIf(<source>, True)`. ✅ cause établie.

### Verdicts

| Mesure | Verdict |
|---|---|
| Défauts | ➕ voir tables ; insérée : `TemplateSize` 104, `TemplatePadding` 0, `WrapCount` 1, barre de défilement oui, navigation non, `NavigationStep` 1, Transition Aucun ; collée : `TemplatePadding` 5 |
| `TemplateSize`, `ShowScrollbar`, `ShowNavigation`, `NavigationStep`, `Transition`, `WrapCount` lus en formule | ➕ impossible (erreur) |
| `Selected` au chargement | ✅ 1re ligne |
| `Selected` après clic | ✅ ligne cliquée, avant l'`OnSelect` d'un enfant |
| `Selected` après changement d'`Items` | ➕ revient à la 1re ligne, même si la ligne sélectionnée existe encore |
| `Default` | ✅ sélectionne et fait défiler jusqu'à la ligne |
| `OnSelect` galerie vs enfant | ➕ clic sur un enfant qui a un `OnSelect` (ou sur un label sans `OnSelect`) : seul l'enfant ; clic sur une zone vide : la galerie |
| Remise en haut au changement d'`Items` | ❌ non, le défilement est conservé |
| `AllItemsCount`, `VisibleIndex` | ✅ voir table |
| Chargement de la page suivante (100 lignes) | ✅ Dataverse et SharePoint : voir « Pagination Dataverse d'une galerie » et « Pagination SharePoint d'une galerie » |
| Accessibilité | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## Form / DataCard

Écran `Screen11`, aperçu Studio. Source `Tâches pp`.

Formulaire inséré par le menu « Formulaire de modification ». Ensuite :

- `DataSource: ='Tâches pp'` saisi dans la barre de formule ;
- champs Projet, Version Number et Titre ajoutés par « Modifier les champs » ;
- YAML copié puis recollé avec `Item: =gItem`, `OnSuccess`, `OnFailure` et `OnReset`, chacun de forme `Collect(colFs, {e: …, mode: Text(Form1.Mode), ls: …})`.

Lecture par un label par propriété, en capture.

### Disposition et cartes générées

YAML écrit par Studio (`Form@2.4.4`, `Variant: Classic`, `Layout: Vertical`) : le formulaire n’écrit que `BorderColor`, `DataSource`, `X`, `Y`. Cartes `TypedDataCard@1.0.7`, `IsLocked: true` :

| Carte | `Variant` | `DataField` | `Default` | `Required` | `Update` | `Width` | `X` / `Y` (YAML) |
|---|---|---|---|---|---|---|---|
| `Projet_DataCard1` | `ClassicComboBoxEdit` | `"pptst_Projet"` | `ThisItem.Projet` | false | `DataCardValue1.Selected` | 266 | 0 / 0 |
| `Version Number_DataCard1` | `ClassicTextualView` | `"versionnumber"` | `ThisItem.'Version Number'` | false | — | 266 | 1 / 0 |
| `Titre_DataCard1` | `ClassicTextualEdit` | `"pptst_titre"` | `ThisItem.Titre` | **true** | `DataCardValue3.Text` | 266 | 2 / 0 |

`DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,<colonne>)`. Titre a en plus `MaxLength: =DataSourceInfo([@'Tâches pp'], DataSourceInfo.MaxLength, pptst_titre)`.

Contrôles d'une carte (`MetadataKey`) :

| Contrôle | `MetadataKey` | Propriétés notables |
|---|---|---|
| `DataCardKey` (`Label`) | `FieldName` | `Text: =Parent.DisplayName`, `AutoHeight: =true`, `Height: =34`, `Wrap: =false`, `X: =30`, `Y: =10`, `Width: =Parent.Width - 60` |
| `DataCardValue` | `FieldValue` | Edit texte : `Classic/TextInput`, `Default: =Parent.Default`, `DelayOutput: =true`, `DisplayMode: =Parent.DisplayMode`, `MaxLength: =Parent.MaxLength`, `BorderColor: =If(IsBlank(Parent.Error), Parent.BorderColor, Color.Red)`, `Y: =DataCardKey.Y + DataCardKey.Height + 5`. Edit lookup : `Classic/ComboBox`, `Items: =Choices([@'Tâches pp'].pptst_Projet)`, `DefaultSelectedItems: =Parent.Default`, `SelectMultiple: =false`. Vue : `Label`, `Text: =Parent.Default`, `AutoHeight: =true` |
| `ErrorMessage` (`Label`) | `ErrorMessage` | `Text: =Parent.Error`, `Visible: =Parent.DisplayMode=DisplayMode.Edit`, `Live: =Live.Assertive`, `AutoHeight: =true`, `Height: =10`, `Size: =14`, `FontWeight.Semibold`, couleur `RGBA(168, 0, 0, 1)`, `Y: =DataCardValue.Y + DataCardValue.Height` |
| `StarVisible` (`Label`) | `FieldRequired` | `Text: ="*"`, `Visible: =And(Parent.Required, Parent.DisplayMode=DisplayMode.Edit)`, `Width: =30`, `Align.Center`, `Y: =DataCardKey.Y` |

Les cartes en vue (Version Number) n'ont ni `ErrorMessage` ni `StarVisible`. YAML complet en annexe.

Valeurs lues (formulaire 800 × 500 par défaut) :

| Mesure | Valeur |
|---|---|
| `Form1.Width` / `Height` | 800 / 500 |
| `Form1.Columns` | ➕ illisible en formule (label en erreur) |
| Cartes `X,Y,Width,Height` lues en formule (mode Edit avec `Item`) | 0,0,266,99 ; **266**,0,266,99 ; **532**,0,266,99 : `X` du YAML = index de colonne, `X` lu = pixels ; 3 colonnes de 266 |
| Hauteur de la carte Titre pendant la saisie qui suit l'erreur | 112, puis 99 après la soumission réussie |
| Sans `Item` (mode Edit, `Item` blank) | le formulaire affiche « Aucun élément à afficher » ; cartes `X,Y,Width,Height` blank |

### Modes

| Action | `Text(Form1.Mode)` | `Text(Form1.DisplayMode)` | `Valid` | `Unsaved` | Rendu |
|---|---|---|---|---|---|
| Chargement, `Item` blank | 0 | edit | false | false | « Aucun élément à afficher » |
| `Set(gItem, First('Tâches pp'))` | 0 | edit | true | false | 3 cartes ; Titre = « Cadrage : rel_001 » dans une zone de saisie ; Version Number = 5545252 ; liste Projet vide ; étoile devant Titre |
| `ViewForm(Form1)` | **2** | **view** | true | false | plus d'étoile ; Titre et Projet affichés dans des zones blanches sans bordure |
| `NewForm(Form1)` | **1** | edit | **false** (Titre requis vide) | false | champs vides, Version Number vide, étoile |

En View, les propriétés lues de l'extérieur restent celles du mode Edit : `Titre_DataCard1.DisplayMode` = edit, `StarVisible2.Visible` = true, `DataCardValue3.DisplayMode` = edit, alors que l'étoile n'est plus à l'écran (relu après 6 s).

### Soumission et validation

| Étape | `Mode` | `Valid` | `Unsaved` | `Error` / `ErrorKind` | `LastSubmit.Titre` | `Updates.Titre` | Évènements |
|---|---|---|---|---|---|---|---|
| `NewForm`, `SubmitForm` à vide | 1 | false | false | « Une entrée est obligatoire ou la valeur d'une entrée n'est pas valide. Champ(s) présentant des problèmes : « Titre ». Veuillez la corriger et réessayer. » / **11** | blank | blank | `OnFailure` (`Form1.Error` = ce texte) |
| saisie « RS-form » dans Titre, Tab | 1 | true | **true** | inchangé : l'erreur précédente reste | blank | RS-form | — |
| `SubmitForm` | **0** | true | false | blank / 0 | **RS-form** | `Cadrage : rel_001` (l'`Item` réaffiché) | `OnSuccess`, avec `Text(Form1.Mode)` = **0** |
| saisie « modif », Tab | 0 | true | true | blank | RS-form | modif | — |
| `ResetForm(Form1)` | 0 | true | **false** | blank | **blank** | Cadrage : rel_001 | `OnReset` |

Rendu de l'échec de validation (capture) :

- bandeau d'erreur en haut de l'app avec le texte de `Form1.Error` ; il reste affiché après la soumission réussie, jusqu'à fermeture manuelle ;
- sous le champ : « Titre est obligatoire. » en rouge gras (`Titre_DataCard1.Error` = `ErrorMessage2.Text`) ;
- bordure de la zone de saisie en rouge.

`ErrorKind` 11 : valeur numérique de `Text(Form1.ErrorKind)` ; une ligne « RS-form » a été créée dans `Tâches pp`.

### Verdicts

| Mesure | Verdict |
|---|---|
| Disposition | ➕ `X` d'une carte : index de colonne dans le YAML, pixels en formule ; 3 colonnes par défaut sur 800 ; `Columns` illisible ; `Layout: Vertical` est un attribut YAML du formulaire, pas une propriété |
| Défauts d'une carte générée | ✅ voir tables (`DataCardKey`, `DataCardValue`, `ErrorMessage`, `StarVisible`) |
| `FormMode` | ✅ Edit 0, New 1, View 2 ; ➕ en View, les propriétés des cartes lues de l'extérieur restent celles d'Edit |
| `SubmitForm` | ✅ `OnSuccess`/`OnFailure` ; ➕ après un `NewForm` soumis, le mode repasse à Edit dès `OnSuccess` et le formulaire réaffiche son `Item`, pas la ligne créée |
| `Unsaved` | ✅ true dès qu'un champ change, false après soumission ou reset |
| `Error` | ➕ garde le message d'échec jusqu'à la soumission suivante, même une fois le champ corrigé |
| `ResetForm` | ✅ valeurs rétablies, `OnReset`, ➕ `LastSubmit` vidé |
| Validation d'un champ requis | ✅ message « <Nom> est obligatoire. », bordure rouge, bandeau global |
| `Layout` horizontal, `NumberOfColumns`, largeur d'un formulaire | ✅ voir « Formulaire : `Layout` et `NumberOfColumns` » ; ➕ `WidthFit` absent du catalogue de `Form` |
| FluidGrid | ⛔ pas de propriété ni de variante de ce nom dans le catalogue (`Variant` : `Classic`, `Modern`) ; non posé |
| Look des cartes, focus, `aria` | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## Classiques restants

Écran `Screen12`, aperçu Studio, thème moderne `OrLibre` (Primary `#796618`).

Contrôles collés **sans** propriétés de style ni de taille, seulement `X`, `Y`, `Items` le cas échéant et un compteur par évènement (`OnChange: =Set(nXX, nXX + 1)`, `OnCheck`, `OnUncheck`, `OnTimerStart`, `OnTimerEnd`). Un label par contrôle lit ses sorties. Les propriétés lues sont celles que le catalogue (`canvas/reference/controls.json`) déclare en sortie.

- `Classic/CheckBox` n'a **pas** d'`OnChange` : le collage échoue avec `PA2108 : Unknown property 'OnChange' for control type 'Classic/CheckBox'`.
- `Default`, `AllowEmptySelection`, `DefaultDate`, `StartYear`, `EndYear`, `IsSearchable`, `ReadOnly` ne sont pas des sorties.
- `SelectMultiple` n'est une sortie que de `ListBox`.

Look, états et accessibilité : [RELEVES-DOM.md](RELEVES-DOM.md).

### Défauts (chargement)

| Contrôle | YAML posé | Valeurs lues |
|---|---|---|
| `Classic/DropDown` | `Items: =["a", "b", "c"]` | `Selected.Value` **a** (1re ligne), `SelectedText.Value` a, 328×40, `Size` 13 |
| `Classic/CheckBox` | — | `Value` false, `Text` **« Option »**, 150×50, `CheckboxSize` 40, `Size` 13 |
| `Classic/Toggle` | — | `Value` false, `TrueText` **« Activée »**, `FalseText` **« Désactivée »**, `ShowLabel` true, 92×28 ; à l'écran, le libellé est rogné (« tivée ») |
| `Classic/Radio` | `Items: =["x", "y", "z"]` | `Selected` **blank**, `Default` blank, `Layout` vertical, `RadioSize` 40, 160×100, `Size` 13 ; la 3e option est coupée par la hauteur |
| `Classic/Slider` | — | `Value` 50, `Min` 0, `Max` 100, `Layout` horizontal, `ShowValue` true, 320×40 ; ➕ **`OnChange` déclenché une fois au chargement** |
| `Classic/DatePicker` | — | `SelectedDate` = date du jour (affichée « 12 novembre 2026 »), `Format` `'shortdate'`, `IsEditable` false, 328×40 |
| `Classic/ComboBox` | `Items: =["p", "q", "r"]` | `Selected` blank, `CountRows(SelectedItems)` blank au chargement, 328×40 ; texte d'invite « Rechercher des éléments » |
| `Rating` | — | `Value` **3**, `Default` 3, `Max` 5, 200×40 |
| `ListBox` | `Items: =["l1", "l2", "l3"]` | `Selected` blank, `CountRows(SelectedItems)` 0, `SelectMultiple` **true**, 328×135 |
| `Timer` | — | `Value` 0, `Duration` **60000**, `Repeat` false, `AutoStart` false, `AutoPause` true, `Text` « 00:00:00 », 160×40 |
| `HtmlViewer` | voir plus bas | 200×40, `Size` 13 |
| `Circle` | — | 100×100, `Fill` `#796618ff` |
| `Arrow` | — | 50×50, `Fill` `#796618ff` ; rendu : flèche droite dans un cercle cerclé, sur fond transparent |

### Interactions

| Action | Résultat |
|---|---|
| Liste déroulante : ouverture | la zone prend un fond jaune vif ; liste a / b / c, la ligne sélectionnée (a) sur fond primaire |
| Choix de « b » | `Selected.Value` b, `OnChange` 1 |
| Clic sur la case | `Value` true, `OnCheck` 1, `OnUncheck` 0 |
| Clic sur l'interrupteur | `Value` true, `OnChange` 1, `OnCheck` 1, `OnUncheck` 0 |
| Clic sur « y » | `Selected.Value` y, `OnChange` 1 |
| Clic sur la 5e étoile | `Value` 5, `OnChange` 1 |
| ListBox : clic sur l2 puis sur l3 | **les deux** sélectionnées (un simple clic ajoute), `Selected.Value` l3 (dernier cliqué), `CountRows(SelectedItems)` 2, `OnChange` 2 |
| ComboBox : ouverture | champ de recherche en haut, liste « **Item 1, Item 2, Item 3, Item 4…** » au lieu de p / q / r |
| ComboBox : clic sur Item 1 | étiquette « Item 1 × » sur fond jaune, la liste **reste ouverte** (sélection multiple par défaut), `OnChange` |
| ComboBox : deuxième clic au même endroit (Item 1, la liste ayant glissé) | désélection ; fin : `Selected` blank, `CountRows(SelectedItems)` 0, `OnChange` 2 |
| Clic sur le Timer | démarre : `OnTimerStart` 1 ; `Value` en ms (6634 après ≈ 6 s), `Text` = temps **écoulé** (« 00:00:06 ») |
| Fin du Timer | `Value` 60000, `Text` « 00:01:00 », `OnTimerEnd` 1, arrêt (`Repeat` false) |
| DatePicker : clic sur l'icône | calendrier : en-tête sur fond primaire « jeudi / novembre / 12 / 2026 » ; flèches mois ; mois et année « novembre 2026 » ; semaine **commençant le dimanche** (dim lun mar mer jeu ven sam) malgré fr-FR ; jour courant sur fond primaire ; boutons « OK » et « Annuler » |
| Clic sur le 20 | `SelectedDate` inchangé, pas d'`OnChange` |
| OK | `SelectedDate` 20 novembre 2026, `OnChange` 1 |
| Slider : clic sur la poignée | `Value` 51, `OnChange` +1 |
| Slider : flèche droite × 5 | `Value` 56, `OnChange` +5 (un par touche) |

### `HtmlViewer`

`HtmlText` posé :

```
<p>par <b>gras</b> <i>it</i> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png' width='40'>
```

À l'écran (200×40) : « par **gras** *it* lien » sur une ligne, la suite coupée par la hauteur, avec une barre de défilement verticale. Le traitement des balises (`script`, `style`, `img`, lien) est à lire dans le DOM.

### Verdicts

| Mesure | Verdict |
|---|---|
| Défauts | ➕ voir table |
| `DropDown` : `Default` | ➕ sans `Default`, la 1re ligne est sélectionnée |
| `CheckBox` : `OnChange` | ➕ n'existe pas ; `OnCheck`/`OnUncheck` seulement |
| `Toggle` : `TrueText`/`FalseText` | ✅ « Activée » / « Désactivée » ; `OnChange` et `OnCheck` partent tous deux |
| `Radio` : `Selected` | ✅ blank sans `Default` |
| `Slider` : rythme d'`OnChange` | ➕ une fois au chargement, une fois par cran clavier ; ✅ au glissé continu (aperçu Studio, `Screen12`, `cSL`, compteur `nSL`) : glissé de 50 à 100 par l'utilisateur → `val=100 n=1` ; glissé de 100 à 29 (`left_click_drag`) → `val=29 n=2` ; glissé lent par l'utilisateur de 29 à 100 → `val=100 n=3` : **+1 par glissé continu**, lent ou rapide. pendant le glissé lent, l'utilisateur voit `Value` changer progressivement mais `nSL` ne s'incrémente qu'**au relâchement** : `Value` suit en direct, `OnChange` part une fois, à la fin |
| `DatePicker` | ➕ choix validé par OK seulement ; semaine commençant le dimanche |
| `ComboBox` | ➕ sélection multiple par défaut. « Item N » : ✅ **reproduit** sur `cCMB` (`Screen12`, aperçu Studio, liste ouverte : « Item 1 », « Item 2 », … plus de 6 lignes, barre de défilement) alors que sa formule `Items` vaut `["p"; "q"; "r"]` ; `cCMB.DisplayFields` valait **`["Value1"]`** (défaut du catalogue, colonne des données d'exemple). Avec `DisplayFields: =["Value"]` puis `Items` réécrit à l'identique : la liste affiche des lignes **vides** (toujours plus de 3, barre de défilement) : la liste reste alimentée par les données d'exemple, pas par `Items`. Un autre ComboBox, `cmbA2` (`Screen20`, mêmes `Items`, aucun `DisplayFields` dans le YAML collé) a `DisplayFields: ["Value"]` (dérivé par Studio) et affiche p, q, r ; sélection de `q` affichée `q` (puce « q × » sans `SelectMultiple: false`). Les YAML exportés (Ctrl+C) de `cCMB` et `cmbA2` sont identiques à l'`OnChange` et à la position près (`DisplayFields` et `SearchFields: =["Value"]`, `Items: =["p", "q", "r"]`). **Test décisif** : le YAML de `cCMB` recollé dans le même `Screen12` (`cCMB_1`) affiche **p, q, r**, alors que l'original, au même moment, affiche toujours des lignes d'exemple vides. Donc : ni le YAML, ni l'écran ne sont en cause ; c'est un **état caché du contrôle d'origine** (non visible dans son YAML) qui lui faisait garder les données d'exemple du catalogue (`DisplayFields: ["Value1"]`, lignes « Item N ») malgré des `Items` corrects. Origine de cet état non établie. Conséquence pour le runtime : le « Item N » est un artefact du contrôle collé à l'origine, pas un comportement du `ComboBox` ; `Items` d'un `ComboBox` classique avec un tableau de texte donne bien les valeurs. `cCMB.DisplayFields` laissé à `["Value"]`, `cCMB_1` laissé dans `Screen12` |
| `Timer` | ✅ `Value` en ms, `Text` = écoulé, `OnTimerStart`/`OnTimerEnd` |
| `Rating` | ✅ `Value` 3 par défaut, clic → valeur de l'étoile ; survol (aperçu Studio, `Screen12`, `cRT`, `Value` 3) : la souris sur la 5e étoile remplit les 5 étoiles, sur la 1re ne remplit que la 1re : **aperçu de remplissage jusqu'à l'étoile survolée**, sans clic ; `Value` non relu pendant le survol |
| `ListBox` | ➕ `SelectMultiple` vrai par défaut : un clic ajoute à la sélection |
| `Lookup`, `Attachments`, `AddMedia` | voir la section « `Lookup`, `Attachments`, `AddMedia` posés seuls » |
| Look, états, accessibilité, icônes | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## DataTable et ModernDataGrid

Écran `Screen14`, aperçu Studio. Les deux contrôles reçoivent `Items: =ForAll(Sequence(30), {n: Value, t: "Ligne " & Value, d: Date(2026, 1, Value)})`.

- `dtA` (`DataTable`, 600×300) : colonnes `DataTableColumn`, `Variant` Number / Textual / DateTime, `FieldName` `"n"` / `"t"` / `"d"`, `FieldDisplayName` N / Texte / Date, `Text: =ThisItem.<champ>`.
- `mdg` (`ModernDataGrid`, 700×300, `OnChange: =Set(nMdg, nMdg + 1)`) : colonnes `ModernDataGridColumn`, mêmes `Variant`, `FieldName` et `FieldDisplayName`.

Lecture par labels (sorties du catalogue).

### DataTable

| Mesure | Valeur |
|---|---|
| `Selected.n` au chargement | **1** (1re ligne, surlignée) |
| `HeadingFill` / `HeadingColor` | `#796618ff` (Primary) / `#ffffffff` |
| `HeadingSize` / `HeadingFontWeight` | 13 / normal |
| `SelectedFill` / `SelectedColor` | **`#efc908ff`** / `#000000ff` |
| `HoverFill` | `#ffd929ff` |
| `Fill` / `Color` / `Size` | `#00000000` / `#000000ff` / 13 |
| `NoDataText` | « Nous n'avons trouvé aucune donnée à afficher pour l'instant » |
| Colonnes `Width` / `AutoWidth` / `Order` | 198 / true / −1, pour les trois |
| Rendu | en-tête plein sur fond primaire, séparateurs jaunes entre en-têtes ; dates « 1 janvier 2026 » ; barres de défilement horizontale et verticale |
| Clic sur la ligne 3 | `Selected.n` 3, ligne surlignée |

### ModernDataGrid

| Mesure | Valeur |
|---|---|
| Rendu au chargement | colonne de cases à cocher + case « tout » dans l'en-tête ; colonnes affichées **Date, Texte, N** (ordre **inverse** du YAML) ; **cellules vides** pour les 30 lignes |
| `Selected` / `CountRows(SelectedItems)` au chargement | blank / blank |
| `Size` / `Color` | 14 / `null` |
| Colonnes `Width` | 150 / 150 / 150 |
| Cases des lignes 2 puis 4 cochées | `CountRows(SelectedItems)` 2, `Selected.n` **4** (dernière cochée), `OnChange` 2 ; lignes cochées sur fond jaune ; case d'en-tête à l'état intermédiaire |
| Clic sur l'en-tête « N » | flèche ↑ dans l'en-tête (tri ascendant) ; cellules toujours vides |

### Verdicts

| Mesure | Verdict |
|---|---|
| DataTable : en-têtes, couleurs, tailles | ✅ voir table ; ➕ `AutoWidth` vrai mais colonnes à 198 |
| DataTable : `Selected` | ➕ 1re ligne au chargement, puis ligne cliquée |
| ModernDataGrid : colonnes | ➕ ordre inverse du YAML. Cellules vides de `Screen14` : ✅ **expliquées** par le YAML lui-même, dont les colonnes portaient le jeton de modèle `%QUALIFIED_DATACARD_FIELD_VALUE.ID%` au lieu d'une formule. Avec `Text: =ThisItem.t` (Textual) et `Text: =Text(ThisItem.d, "yyyy-mm-dd")` (DateTime), les cellules s'affichent sur une table en mémoire (`Screen20`, aperçu). colonne `Number` : ✅ **expliquée** (trouvée à la main par l'utilisateur dans `Screen20`). Cellules vides avec `Value: =ThisItem.n` (et `=Text(ThisItem.n)`) tant que `FieldVariantName` valait le jeton `="%DATACARD_FIELD_VARIANT_NAME.ID%"`. Une colonne ajoutée par l'interface de Studio (`n_Colonne1`, `IsLocked: true`) a `FieldVariantName: ="numberColumn"` et `Value: =ThisItem.n` : elle affiche 1 à 5. Propriétés de la variante `Number` (liste Studio) : `ContentLanguage`, `FieldDisplayName`, `Icon`, `Value`, `Visible`, `Width` ; avec `Icon: ="Airplane"` et `Value: =12`, la colonne affiche une icône dans chaque ligne. L'annexe `Screen14` garde les jetons tels que collés |
| ModernDataGrid : sélection | ➕ multiple par défaut (cases), `Selected` = dernière ligne cochée, `OnChange` à chaque case |
| ModernDataGrid : tri | ✅ tri au clic d'en-tête (flèche) |
| Look au pixel, `aria`, clavier | ⛔ ici ; dans [RELEVES-DOM.md](RELEVES-DOM.md) |

## `Lookup`, `Attachments`, `AddMedia` posés seuls

`Screen15`, contrôles posés par collage YAML, valeurs lues par des `Label` dans l'éditeur Studio (pas au player publié ni en aperçu). Annexe : [Screen15](#screen15--lookup-attachments-addmedia).

| Contrôle | Propriété | Valeur lue |
|---|---|---|
| `Lookup` | `Height` / `Width` | 40 / 328 |
| | `Valid` / `DisplayMode` | `true` / `Edit` |
| | `Items` | blank : `CountRows(lkp.Items)` est vide (`DataSource: =Contacts` posé ; posé avec un `DisplayFields` invalide, voir plus bas : même résultat avec `DisplayFields: =1`) |
| | `SelectedText`, `Selected` | `Text(lkp.SelectedText)` et `Text(lkp.Selected)` étaient en erreur parce que ce sont des **enregistrements** (de la table source), pas du texte : `Text()` n'en accepte pas. Lus par champ (`lkCx.Selected.pptst_nom`, `lkCx.SelectedText.pptst_nom`) dans une carte de formulaire : vides (voir plus bas) |
| `Attachments` | `Height` (posé à 200) / `Width` | 200 / 330 (catalogue : 520 / 575) |
| | `MaxAttachments` | 6 |
| | `CountRows(Attachments)` | 0 |
| | `AddAttachmentText` | `Joindre un fichier` |
| | `NoAttachmentsText` | `Il n'y a aucun fichier joint.` |
| | `MaxAttachmentsText` | `Le nombre maximal de fichiers est atteint.` |
| `AddMedia` | `Height` (posé à 200) / `Width` | 200 / 328 (catalogue : 432 / 575) |
| | `Text` | `Appuyer ou cliquer pour ajouter une image` |
| | `ChangePictureText` | `Modifier l'image` |
| | `FileName`, `Media`, `Error` | vides |

Collage refusé pour `Lookup` avec `Items` ou `SearchFields` (PA2108 : propriété inconnue) : ce sont des sorties, pas des entrées.

| Verdict | |
|---|---|
| Rendu vide de `Attachments`, `AddMedia` | ✅ relevé (textes et tailles ci-dessus) |
| `Lookup` dans une carte `ClassicLookupEdit` (colonne lookup Dataverse `Projet`), aperçu Studio | ❌ sans effet dans cette configuration (refait avec `DisplayFields` et `Item` du formulaire corrects : même résultat ; cause non établie, une carte générée par Studio n'a pas été obtenue) : rendu d'une liste déroulante à chevron, **vide** alors que la tâche a un `Projet` (`Default: =Parent.Default`, `DataSource: ='Projets pp'`, `DisplayFields: =1` ; `DisplayFields` est un **nombre**, `["pptst_nom"]` donne « Valeur Number attendue » mais le résultat est le même) ; liste ouverte : « Affichage de 0 résultat(s) » ; frappe dans le champ sans effet ; `CountRows(Items)`, `Selected.pptst_nom`, `SelectedText.pptst_nom` vides alors que la tâche et le projet existent. `CountRows(Items)` est **vide** (pas 0) : `Items` n'est pas initialisé. Aucune page Microsoft Learn pour ce contrôle ; la doc dit qu'une colonne lookup Dataverse ou SharePoint est rendue par un Drop down / ComboBox dans une appli générée |
| Carte d'une colonne lookup Dataverse (`Projet`), générée par Studio (formulaire inséré à la main) | ✅ `Variant: ClassicComboBoxEdit`, contrôle **`Classic/ComboBox`** (pas `Lookup`) : `Items: =Choices([@'Tâches pp'].pptst_Projet)`, `DefaultSelectedItems: =Parent.Default`, `DisplayFields: =["pptst_nom"]`, `SearchFields: =["pptst_nom"]`, champ affiché « Rechercher des éléments » ; fonctionne. Studio ne génère jamais le contrôle `Lookup` pour un formulaire |
| `Lookup` : disponibilité | ➕ présent dans le catalogue (`controls.json`), accepté au collage YAML, mais **absent du menu Insérer** de Studio (constaté par l'utilisateur) : contrôle caché ou hérité |
| `Lookup` : formules | ➕ `SelectedText` est un enregistrement de la table source (`JSON` refusé : contient un fichier multimédia ; `.Value` inconnu) ; `Form.Item` n'est pas lisible |
| `Attachments`, `AddMedia` avec fichiers | ✅ aperçu Studio, fichier joint à la main par l'utilisateur : `att` → `CountRows(Attachments)` **1**, ligne avec icône de document, nom (tronqué par la largeur) suivi de « Non enreg… » (non enregistré) et d'une croix de suppression, lien « Joindre un fichier » conservé sous la liste, `MaxAttachments` 6, textes inchangés. `am` → `FileName` **`logo.png`**, `Media` **`appres://blobmanager/<id>/2`**, `Error` vide, texte « Modifier l'image » (bouton au centre du cadre) ; `AddMedia` **n'affiche pas l'image** (cadre + bouton seulement, constaté par l'utilisateur) : il faut un contrôle Image avec `Image: =am.Media` (l'utilisateur l'a ajouté : le logo s'affiche). Avec un 2e fichier (`test.fx`) puis un fichier trop gros : `CountRows(Attachments)` **2** ; 3 lignes visibles : les deux fichiers (« Non enregistré ») et une **ligne rouge** « Fichier trop volumineux. 10 … » (texte tronqué par la largeur, pas de bulle au survol) avec icône d'erreur et croix ; la ligne en erreur **n'est pas comptée** dans les pièces jointes ; le lien « Joindre un fichier » reste en dernière ligne (fond primaire quand il a le focus). Composant élargi (`w=685`) : message complet **« Fichier trop volumineux. 10 Mo maximum »** (la troncature venait de la largeur de 330). À **6 fichiers** (`n=6`, `max=6`) : le lien « Joindre un fichier » est **remplacé** par le texte « Le nombre maximal de fichiers est atteint. » (`MaxAttachmentsText`), la ligne rouge reste affichée et non comptée, la liste défile (barre verticale à droite, hauteur 200), les `.png` ont une icône d'image (les autres fichiers une icône de document). **Suppression** (clic sur la croix de `test.fx`, 2e ligne) : `CountRows(Attachments)` **6 → 5**, la ligne disparaît, les suivantes remontent ; la ligne survolée prend un fond jaune et la croix un cadre pointillé (focus) ; `am` inchangé (`FileName` toujours `logo.png`). Note : une pièce jointe n'existe que le temps de l'aperçu (Échap ou relance de l'aperçu les vide). ⛔ player publié |
| Valeurs au player publié | ⛔ non republié ; seules les valeurs de l'éditeur sont lues |

## Formulaire : `Layout` et `NumberOfColumns`

`Screen16`, aperçu Studio, deux copies de `Form1` de `Screen11` (cartes Projet, Version Number, Titre ; `Item: =First('Tâches pp')`), valeurs lues par `Copy(lbH.Text & lbN.Text)` puis `Get-Clipboard`. Seuls changent `Layout`, `NumberOfColumns`, `Width` et la position.

| Formulaire | YAML | `Width` × `Height` | Carte Projet `X,Y,W,H` | Carte Version Number | Carte Titre |
|---|---|---|---|---|---|
| `Form1H` | `Layout: Horizontal` | 800 × 500 | 0,0,266,99 | 266,0,266,99 | 532,0,266,99 |
| `Form1N` | `Layout: Vertical`, `NumberOfColumns: =1`, `Width: =400` | 400 × 500 | 0,0,266,99 | 0,99,266,**76** | 0,175,266,99 |

- `Layout: Horizontal` : positions identiques à celles de `Screen11` (`Layout: Vertical`), 3 colonnes de 266.
- `NumberOfColumns: =1` : une colonne, cartes empilées ; leur largeur reste **266** (le formulaire en fait 400) ; la carte en vue (Version Number) mesure 76 de haut, contre 99 en édition.
- Rendu : les cartes ne s'étirent pas à la largeur du formulaire.

YAML : celui de `Form1` de [Screen11](#screen11--form--datacard), renommé (suffixe `H` / `N` sur les contrôles) avec les changements ci-dessus ; labels `lbH` et `lbN` : `"<form>=" & Form.Width & "x" & Form.Height` puis `X,Y,Width,Height` de chaque carte.

## Pagination Dataverse d'une galerie

`Screen17`, aperçu Studio. `Items: =Filter('Tâches pp', StartsWith(Titre, "RS-pg"))` sur 250 lignes `RS-pg001` à `RS-pg250`, créées par `ForAll(Sequence(250), Patch('Tâches pp', Defaults('Tâches pp'), {Titre: "RS-pg" & Text(Value, "000")}))` (environ 2,5 min). Lecture : `Copy(JSON({c: galP.AllItemsCount, n: CountRows(galP.AllItems), vi: galP.VisibleIndex, last: Last(galP.AllItems).Titre}))`, puis `Get-Clipboard`. Gabarit de ligne : hauteur par défaut (environ 260 px).

| État | `AllItemsCount` | `CountRows(AllItems)` | `Last(AllItems).Titre` | `VisibleIndex` |
|---|---|---|---|---|
| Chargement | **100** | **100** | RS-pg100 | 1 |
| Après 50 crans de molette | 100 | 100 | RS-pg100 | 18 |
| Après glissé de la barre de défilement vers le bas | **250** | **250** | RS-pg250 | 199 |
| Glissé par pas, lecture à chaque pas | 100 | 100 | RS-pg100 | 59, 77, 88, 92, 95, 96 |
| Pas suivant | **200** | **200** | RS-pg200 | 99 |

- La galerie charge une première page de **100** lignes ; `AllItemsCount` n'annonce pas le total.
- Les pages suivantes sont servies par blocs de **100** lignes, quand le défilement atteint la fin des lignes chargées : toujours 100 lignes à `VisibleIndex` 96, 200 à 99 (la ligne 100 devient visible). Le glissé lointain enchaîne les pages (250 en tout).
- Requêtes au Monitor (`galP`, `Items`) :
  - 1re page : `GET pptst_pptaches?$filter=startswith(pptst_titre,'RS-pg')&$select=pptst_pptacheid,pptst_titre&$count=true`, **sans `$top`** ni `odata.maxpagesize` (100 lignes, 12 225 octets).
  - Page suivante : opération `getMoreRows`, même `$filter`/`$select`/`$count=true` plus `$skiptoken=<cookie pagenumber="2" pagingcookie="…">` (le cookie renvoyé par le serveur, avec la première et la dernière clé de la page précédente) ; 100 lignes, 17 418 octets, au moment où `VisibleIndex` passe de 96 à 99.
- Lignes supprimées ensuite par `RemoveIf` (`reste=0`) ; l'écran garde ses boutons « Créer 250 », « Lire », « Supprimer » (YAML en annexe, `Screen17`).

## Pagination SharePoint d'une galerie

Tenant GOULWEN-DEV, app « PP Runtime - SharePoint », écran ajouté `Screen2` (aperçu Studio, Monitor ouvert). Source : liste SharePoint `test_transformation_Voitures` du site `SharepointSandbox-Goulwen` (connecteur `sharepointonline`), **81 lignes d'origine** (`Title` = GUID). `Items: =Filter(test_transformation_Voitures, StartsWith(Title, "RS-pg"))` sur **250 lignes** `RS-pg001` à `RS-pg250` créées par `ForAll(Sequence(250), Patch(test_transformation_Voitures, Defaults(test_transformation_Voitures), {Title: "RS-pg" & Text(Value, "000")}))` (une seule exécution, environ 5 min, 250 `patchCreateRow` au Monitor). Lecture : même `Copy(JSON({c: galSp.AllItemsCount, n: CountRows(galSp.AllItems), vi: galSp.VisibleIndex, last: Last(galSp.AllItems).Title}))`. Gabarit de ligne par défaut (environ 260 px), glissé de la barre de défilement par pas, lecture à chaque pas.

| État | `AllItemsCount` | `CountRows(AllItems)` | `Last(AllItems).Titre` | `VisibleIndex` |
|---|---|---|---|---|
| Chargement | **100** | **100** | RS-pg100 | 1 |
| Glissé par pas | 100 | 100 | RS-pg100 | 59, 76, 88, 92, 93 |
| Pas suivant | **200** | **200** | RS-pg200 | 99 |
| Glissé jusqu'en bas | **250** | **250** | RS-pg250 | 199 |

- Mêmes chiffres que Dataverse : première page de **100** lignes, pages suivantes de 100 servies quand la dernière ligne chargée devient visible (toujours 100 à `vi` 93, 200 à 99), dernière page de **50** lignes.
- Monitor : opérations `getMoreRows` (+ `getMoreRowsCount`, message « Récupération de la page de données suivante, réception de 100 lignes » puis « … 50 lignes »). Requête : `GET …/connectors/runtime/invoke/…/apis/sharepointonline/connections/<id>/datasets/<site>/tables/<liste>/items?$filter=startswith(Title,'RS-pg')&$select=ID,Title&$top=100&$skiptoken=Paged=TRUE&p_ID=<ID de la dernière ligne de la page précédente>&RootFolder=/sites/SharepointSandbox-Goulwen/Lists/test_transformation_Voitures`. Page 2 : `p_ID=217` ; page 3 : `p_ID=317` (le `$top` reste 100, la réponse n'en contient que 50). Réponses : 247 091 octets (100 lignes, colonnes d'origine incluses) puis 123 261 octets (50 lignes). Le paging n'est pas un `$skip` mais un jeton sur l'`ID` de la dernière ligne vue. La 1re requête (chargement) n'a pas été capturée (moniteur vidé juste avant l'aperçu).
- Schéma de la liste (lu par `JSON(DropColumns(First(…), '{Attachments}'))`) : `Title`, `field_1` (plaque), `field_10` (image en base64), colonnes choix à valeurs multiples (`Test_x002d_choix`), choix simple (`Test_x002d_choix_x002d_2`), personnes (`Test_x002d_personnes`), `Author`, `Editor`, `Created`, `Modified`, `ID`, et une colonne **`{Attachments}`** (table de pièces jointes) que `JSON` refuse de sérialiser. `DropColumns` veut un identificateur (`'{Attachments}'`), pas une chaîne.
- Lignes supprimées ensuite par `RemoveIf` (`reste=0 total=81`).

## Non relevé à ce jour

| Section | Raison |
|---|---|
| Icônes | les 180 `Classic/Icon` sont posés sur `Screen13` (`ic<Nom>`, 64×64) ; l'extraction des SVG se fait dans le DOM : [RELEVES-DOM.md](RELEVES-DOM.md) |
| Pagination SharePoint | demande une liste de plus de 250 éléments et une app sur GOULWEN-DEV (autre tenant) |
| Pagination Dataverse : seuil de déclenchement, `$skiptoken` | voir « Pagination Dataverse d'une galerie » |
| Annexe YAML des écrans | à copier en fin de relevé |


## Données de test laissées sur gd-dev

Aucune. Les lignes `RS-photo` (`Projets pp`), `RS-form` (`Tâches pp`) et `RS-lk` ont été supprimées (compte relu à 0 par `Copy`). L'association N-N Essai `Enfant` ↔ `Grondin` a été retirée puis rétablie.

## Annexe : YAML des écrans de relevé

App « Relevés » (gd-dev), un écran par lot, obtenus par « Copier » sur l'écran dans l'arborescence. Screen13 (icônes) est généré : un Classic/Icon 64×64 par valeur de l'énumération Icon (180, liste dans canvas/reference/controls.json), nommé ic<Nom>, X: =10 + (i % 18) * 75, Y: =10 + floor(i / 18) * 70.

À coller par blocs : voir la méthode d'en-tête (YAML dans le presse-papiers, clic droit sur le canevas, Échap, clic, Ctrl+V).

### Screen3 : Thèmes classiques (contrôles posés sans Size)

```yaml
Screens:
  Screen3:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - lblT:
          Control: Label@2.5.1
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            Font: =Font.'Open Sans'
            Text: ="Label sans Size"
            X: =40
            Y: =40
      - btnT:
          Control: Classic/Button@2.2.0
          Properties:
            BorderColor: =ColorFade(Self.Fill, -15%)
            Color: =RGBA(255, 255, 255, 1)
            DisabledBorderColor: =RGBA(166, 166, 166, 1)
            Fill: =RGBA(164, 38, 44, 1)
            Font: =Font.'Open Sans'
            HoverBorderColor: =ColorFade(Self.BorderColor, 20%)
            HoverColor: =RGBA(255, 255, 255, 1)
            HoverFill: =ColorFade(RGBA(164, 38, 44, 1), -20%)
            PressedBorderColor: =Self.Fill
            PressedColor: =Self.Fill
            PressedFill: =Self.Color
            X: =40
            Y: =120
      - tiT:
          Control: Classic/TextInput@2.3.2
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            Font: =Font.'Open Sans'
            HoverBorderColor: =RGBA(89, 0, 0, 1)
            HoverFill: =RGBA(222, 179, 184, 1)
            X: =40
            Y: =200
      - btnCopyT:
          Control: Classic/Button@2.2.0
          Properties:
            BorderColor: =ColorFade(Self.Fill, -15%)
            Color: =RGBA(255, 255, 255, 1)
            DisabledBorderColor: =RGBA(166, 166, 166, 1)
            Fill: =RGBA(164, 38, 44, 1)
            Font: =Font.'Open Sans'
            HoverBorderColor: =ColorFade(Self.BorderColor, 20%)
            HoverColor: =RGBA(255, 255, 255, 1)
            HoverFill: =ColorFade(RGBA(164, 38, 44, 1), -20%)
            OnSelect: |-
              =Copy(JSON({lblSize: lblT.Size, lblFW: Text(lblT.FontWeight), lblFont: lblT.Font, lblColor: lblT.Color, btnSize: btnT.Size, btnFW: Text(btnT.FontWeight), btnFont: btnT.Font, btnFill: btnT.Fill, tiSize: tiT.Size, tiFW: Text(tiT.FontWeight), tiFont: tiT.Font}))
            PressedBorderColor: =Self.Fill
            PressedColor: =Self.Fill
            PressedFill: =Self.Color
            Text: ="Copier"
            X: =40
            Y: =300
      - Label1:
          Control: Label@2.5.1
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            Font: =Font.'Open Sans'
            X: =60
            Y: =60
      - Button1:
          Control: Classic/Button@2.2.0
          Properties:
            BorderColor: =ColorFade(Self.Fill, -15%)
            Color: =RGBA(255, 255, 255, 1)
            DisabledBorderColor: =RGBA(166, 166, 166, 1)
            Fill: =RGBA(164, 38, 44, 1)
            Font: =Font.'Open Sans'
            HoverBorderColor: =ColorFade(Self.BorderColor, 20%)
            HoverColor: =RGBA(255, 255, 255, 1)
            HoverFill: =ColorFade(RGBA(164, 38, 44, 1), -20%)
            PressedBorderColor: =Self.Fill
            PressedColor: =Self.Fill
            PressedFill: =Self.Color
            X: =80
            Y: =80
      - TextInput1:
          Control: Classic/TextInput@2.3.2
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            Font: =Font.'Open Sans'
            HoverBorderColor: =RGBA(89, 0, 0, 1)
            HoverFill: =RGBA(222, 179, 184, 1)
            X: =100
            Y: =100
```

### Screen4 : Délégation N-N

```yaml
Screens:
  Screen4:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - galNN1:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =400
            Items: =Filter('Essais pp', CountRows(Contacts) > 0)
            TemplateSize: =40
            Width: =250
            X: =10
            Y: =40
          Children:
            - galNN1Lbl:
                Control: Label@2.5.1
                Properties:
                  Height: =36
                  Text: =ThisItem.Libellé
                  Width: =240
      - galNN2:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =400
            Items: =Filter('Essais pp', !IsEmpty(Contacts))
            TemplateSize: =40
            Width: =250
            X: =280
            Y: =40
          Children:
            - galNN2Lbl:
                Control: Label@2.5.1
                Properties:
                  Height: =36
                  Text: =ThisItem.Libellé
                  Width: =240
      - galNN3:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =400
            Items: =Filter('Essais pp'; "Anne" in Contacts.Nom)
            TemplateSize: =40
            Width: =250
            X: =550
            Y: =40
          Children:
            - galNN3Lbl:
                Control: Label@2.5.1
                Properties:
                  Height: =36
                  Text: =ThisItem.Libellé
                  Width: =240
      - galNN4:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =400
            Items: =Filter('Essais pp', LookUp(Contacts, Nom = "Anne") <> Blank())
            TemplateSize: =40
            Width: =250
            X: =820
            Y: =40
          Children:
            - galNN4Lbl:
                Control: Label@2.5.1
                Properties:
                  Height: =36
                  Text: =ThisItem.Libellé
                  Width: =240
      - lblNN5:
          Control: Label@2.5.1
          Properties:
            Text: =CountIf('Essais pp', CountRows(Contacts) > 0)
            X: =1090
            Y: =40
      - lblNNa:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="a=" & CountRows(First('Essais pp').Contacts)
            Width: =1300
            X: =10
            Y: =460
      - lblNNb:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="b=" & CountRows(Filter('Essais pp' As e, CountRows(e.Contacts) > 0))
            Width: =1300
            X: =10
            Y: =490
      - lblNNc:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="c=" & CountRows(Filter(AddColumns('Essais pp', nb, CountRows(Contacts)), nb > 0))
            Width: =1300
            X: =10
            Y: =520
      - lblNNd:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="d=" & Concat(First('Essais pp').Contacts, Nom, ",")
            Width: =1300
            X: =10
            Y: =550
      - lblNNe:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="e=" & CountRows(Filter(Contacts, CountRows('Essais pp') > 0))
            Width: =1300
            X: =10
            Y: =580
      - lblNNf:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="f=" & CountRows(ForAll('Essais pp' As e, If(CountRows(e.Contacts) > 0, e)))
            Width: =1300
            X: =10
            Y: =610
      - lblNNd2:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="d2=" & Concat(First('Essais pp').Contacts, lastname, ",")
            Width: =1300
            X: =10
            Y: =640
      - lblNN3b:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="3b=" & CountRows(Filter('Essais pp'; "Anne" in Contacts.lastname))
            Width: =1300
            X: =10
            Y: =670
      - lblNN4b:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: ="4b=" & CountRows(Filter('Essais pp', LookUp(Contacts, lastname = "Anne") <> Blank()))
            Width: =1300
            X: =10
            Y: =700
      - galNN6:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =300
            Items: ='Essais pp'
            TemplateSize: =40
            Width: =270
            X: =1090
            Y: =100
          Children:
            - galNN6Lbl:
                Control: Label@2.5.1
                Properties:
                  Height: =36
                  Text: |-
                    =ThisItem.Libellé & " : " & CountRows(ThisItem.Contacts)
                  Width: =260
      - btnNNcol:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =ClearCollect(colE, 'Essais pp'); Set(nnCol, CountRows(Filter(colE, CountRows(Contacts) > 0)))
            Text: ="col"
            X: =1090
            Y: =420
      - lblNNg:
          Control: Label@2.5.1
          Properties:
            Text: ="g=" & nnCol
            X: =1090
            Y: =480
```

### Screen5 : Images : URL externes

```yaml
Screens:
  Screen5:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - imgOk:
          Control: Image@2.2.3
          Properties:
            CalculateOriginalDimensions: =true
            Height: =300
            Image: ="https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png"
            Width: =300
            X: =10
            Y: =10
      - imgBig:
          Control: Image@2.2.3
          Properties:
            CalculateOriginalDimensions: =true
            Height: =300
            Image: =urlBig
            Width: =300
            X: =320
            Y: =10
      - imgBad:
          Control: Image@2.2.3
          Properties:
            CalculateOriginalDimensions: =true
            Height: =300
            Image: ="https://pp-releve.invalid/x.png"
            Width: =300
            X: =630
            Y: =10
      - tmrImg:
          Control: Timer@2.1.0
          Properties:
            Duration: =100
            OnTimerEnd: |-
              =Collect(colImg, {n: CountRows(colImg), bw: imgBig.OriginalWidth, bh: imgBig.OriginalHeight, bdw: imgBig.DisplayedWidth, bx: imgBig.EXIFOrientation, xw: imgBad.OriginalWidth, xdw: imgBad.DisplayedWidth, xx: imgBad.EXIFOrientation}); If(CountRows(colImg) >= 60, Set(runImg, false))
            Repeat: =runImg
            Start: =runImg
            X: =950
            Y: =10
      - btnImgGo:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Clear(colImg); Set(urlBig, "https://upload.wikimedia.org/wikipedia/commons/3/3f/Fronalpstock_big.jpg?r=" & Text(Rand())); Collect(colImg, {n: -1, bw: imgBig.OriginalWidth, bh: imgBig.OriginalHeight, bdw: imgBig.DisplayedWidth, bx: imgBig.EXIFOrientation, xw: imgBad.OriginalWidth, xdw: imgBad.DisplayedWidth, xx: imgBad.EXIFOrientation}); Set(runImg, true)
            Text: ="Go"
            X: =950
            Y: =100
      - btnImgCopy:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({ok: {ow: imgOk.OriginalWidth, oh: imgOk.OriginalHeight, dw: imgOk.DisplayedWidth, dh: imgOk.DisplayedHeight, ox: imgOk.ImagePositionOffsetX, oy: imgOk.ImagePositionOffsetY, ex: imgOk.EXIFOrientation, owBlank: IsBlank(imgOk.OriginalWidth)}, bad: {ow: imgBad.OriginalWidth, oh: imgBad.OriginalHeight, dw: imgBad.DisplayedWidth, dh: imgBad.DisplayedHeight, ex: imgBad.EXIFOrientation, owBlank: IsBlank(imgBad.OriginalWidth), dwBlank: IsBlank(imgBad.DisplayedWidth), exBlank: IsBlank(imgBad.EXIFOrientation), err: IsError(imgBad.OriginalWidth)}, big: {url: urlBig, ow: imgBig.OriginalWidth, oh: imgBig.OriginalHeight}, ticks: colImg}))
            Text: ="Copier"
            X: =950
            Y: =160
      - btnImgCopy2:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({ok: {ow: imgOk.OriginalWidth, oh: imgOk.OriginalHeight, dw: imgOk.DisplayedWidth, dh: imgOk.DisplayedHeight, ex: imgOk.EXIFOrientation, owBlank: IsBlank(imgOk.OriginalWidth)}, bad: {ow: imgBad.OriginalWidth, oh: imgBad.OriginalHeight, dw: imgBad.DisplayedWidth, dh: imgBad.DisplayedHeight, ex: imgBad.EXIFOrientation, owBlank: IsBlank(imgBad.OriginalWidth), dwBlank: IsBlank(imgBad.DisplayedWidth), exBlank: IsBlank(imgBad.EXIFOrientation), err: IsError(imgBad.OriginalWidth)}, big: {url: urlBig, ow: imgBig.OriginalWidth, oh: imgBig.OriginalHeight}, ticks: colImg}))
            Text: ="Copier2"
            X: =950
            Y: =220
```

### Screen6 : Images : colonne Dataverse

```yaml
Screens:
  Screen6:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - imgPhSrc:
          Control: Image@2.2.3
          Properties:
            Height: =50
            Image: ="data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAASwAAABkCAIAAACzY5qXAAABUklEQVR42u3TAQkAAAzDsCmZfymXdR2DQBUUkms1nQfrxQMIBaEghFAQCkJBCKEgFISCEEJBKAgFIYSCUBAKQggFoSAUhBAKQkEoCCEUhIJQEEIoCAWhIIRQEApCQQihIBSEghBCQSgIBSGEglAQCkIIBaEgFIQQCkJBKAghFISCUBBCKAgFIYSCUBAKQggFoSAUhBAKQkEoCCEUhIJQEEIoCAWhIIRQEApCQQihIBSEghBCQSgIBSGEglAQCkIIBaEgFIQQCkJBKAghFISCUBBCKAgFoSCEUBAKQkEIoSAUhIIQQkEoCCH0AEJBKAghFISCUBBCKAgFoSCEUBAKQkEIoSAUhIIQQkEoCAUhhIJQEApCCAWhIBSEEApCQSgIIRSEglAQQigIBaEghFAQCkJBCKEgFISCEEJBKAgFIYSCUBAKQggFoSCUBxAKQkEIoZZ7wo4Lun8s1hsAAAAASUVORK5CYII="
            Width: =150
            X: =200
      - btnPhNew:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "RS-photo", pptst_photo: imgPhSrc.Image})
            Text: ="Créer"
            X: =10
            Y: =10
      - galPh:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =600
            Items: =Filter('Projets pp', StartsWith(pptst_nom, "RS-"))
            TemplateSize: =200
            Width: =1300
            X: =10
            Y: =70
          Children:
            - imgPhV:
                Control: Image@2.2.3
                Properties:
                  CalculateOriginalDimensions: =true
                  Height: =180
                  Image: =ThisItem.pptst_photo
                  Width: =300
            - imgPhF:
                Control: Image@2.2.3
                Properties:
                  CalculateOriginalDimensions: =true
                  Height: =180
                  Image: =ThisItem.pptst_photo.Full
                  Width: =300
                  X: =320
            - btnPhCopy:
                Control: Classic/Button@2.2.0
                Properties:
                  OnSelect: |-
                    =Copy(JSON({v: ThisItem.pptst_photo, f: ThisItem.pptst_photo.Full, iV: {ow: imgPhV.OriginalWidth, oh: imgPhV.OriginalHeight, dw: imgPhV.DisplayedWidth, dh: imgPhV.DisplayedHeight}, iF: {ow: imgPhF.OriginalWidth, oh: imgPhF.OriginalHeight, dw: imgPhF.DisplayedWidth, dh: imgPhF.DisplayedHeight}}))
                  Text: ="Copier"
                  X: =650
                  Y: =10
            - btnPhCopy2:
                Control: Classic/Button@2.2.0
                Properties:
                  OnSelect: |-
                    =Copy(JSON({iV: {ow: imgPhV.OriginalWidth, oh: imgPhV.OriginalHeight, dw: imgPhV.DisplayedWidth, dh: imgPhV.DisplayedHeight}, iF: {ow: imgPhF.OriginalWidth, oh: imgPhF.OriginalHeight, dw: imgPhF.DisplayedWidth, dh: imgPhF.DisplayedHeight}}))
                  Text: ="Copier2"
                  X: =650
                  Y: =80
      - lblPhA:
          Control: Label@2.5.1
          Properties:
            Height: =25
            Text: =First(galPh.AllItems).pptst_photo
            Width: =1300
            X: =10
            Y: =680
      - lblPhB:
          Control: Label@2.5.1
          Properties:
            Height: =25
            Text: ="" & First(galPh.AllItems).pptst_photo.Full
            Width: =1300
            X: =10
            Y: =710
      - lblPhC:
          Control: Label@2.5.1
          Properties:
            Height: =25
            Text: =JSON(First(galPh.AllItems).pptst_photo, JSONFormat.IgnoreBinaryData)
            Width: =1300
            X: =10
            Y: =740
      - btnPhTxt:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({a: lblPhA.Text, b: lblPhB.Text, c: lblPhC.Text, d: "" & First(galPh.AllItems).pptst_photo, n: CountRows(galPh.AllItems)}))
            Text: ="CopyTxt"
            X: =1000
            Y: =10
      - btnPhTxt2:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({a: lblPhA.Text, b: lblPhB.Text, n: CountRows(galPh.AllItems)}))
            Text: ="CopyTxt2"
            X: =1000
            Y: =70
      - btnPhTxt3:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({v: "" & First(galPh.AllItems).pptst_photo, vv: "" & First(galPh.AllItems).pptst_photo.Value, f: "" & First(galPh.AllItems).pptst_photo.Full, v2: "" & Last(galPh.AllItems).pptst_photo, f2: "" & Last(galPh.AllItems).pptst_photo.Full}))
            Text: ="CopyTxt3"
            X: =1000
            Y: =130
      - btnPhTxt4:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({vv: "" & First(galPh.AllItems).pptst_photo.Value, f: "" & First(galPh.AllItems).pptst_photo.Full, vv2: "" & Last(galPh.AllItems).pptst_photo.Value, f2: "" & Last(galPh.AllItems).pptst_photo.Full}))
            Text: ="CopyTxt4"
            X: =1000
            Y: =190
```

### Screen7 : Patch d'une ligne recréée, lookup vidé

```yaml
Screens:
  Screen7:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - btnLk1:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Set(gP, Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "RS-lk"})); Set(gT, Patch('Tâches pp', Defaults('Tâches pp'), {Titre: "RS-lk", Projet: gP}))
            Text: ="1 Créer"
            Width: =300
            X: =10
            Y: =10
      - btnLk2:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Remove('Tâches pp', gT)
            Text: ="2 Supprimer"
            Width: =300
            X: =10
            Y: =70
      - btnLk3:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Set(gR, IfError(Patch('Tâches pp', gT, {Titre: "RS-lk-2", Projet: Blank()}), Set(gErr, JSON(FirstError, JSONFormat.IgnoreUnsupportedTypes)); Blank())); Set(gErrs, CountRows(Errors('Tâches pp')))
            Text: ="3 Patch"
            Width: =300
            X: =10
            Y: =130
      - btnLk4:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({gErr: gErr, nErrs: gErrs, rIsBlank: IsBlank(gR), found: CountRows(Filter('Tâches pp', Titre = "RS-lk-2")), projetBlank: IsBlank(LookUp('Tâches pp', Titre = "RS-lk-2").Projet), sameId: LookUp('Tâches pp', Titre = "RS-lk-2").'Tâche pp' = gT.'Tâche pp'}))
            Text: ="4 Copier"
            Width: =300
            X: =10
            Y: =190
      - btnLk5:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =RemoveIf('Tâches pp', StartsWith(Titre, "RS-lk")); RemoveIf('Projets pp', pptst_nom = "RS-lk")
            Text: ="5 Nettoyer"
            Width: =300
            X: =10
            Y: =250
```

### Screen8 : Relate / Unrelate, tailles d'écran, navigation (écran de démarrage)

```yaml
Screens:
  Screen8:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - btnRr0:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Set(gE, First('Essais pp')); Set(gC, First(gE.Contacts)); Set(gN0, CountRows(gE.Contacts))
            Text: ="0 Charger"
            Width: =320
            X: =10
            Y: =10
      - btnRrA:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Set(vA, IfError(Relate(gE.Contacts, gC); "ok", "ERR kind=" & Text(FirstError.Kind) & " msg=" & FirstError.Message)); Set(vAn, CountRows(Errors('Essais pp')))
            Text: ="A Relate présent (IfError)"
            Width: =320
            X: =10
            Y: =70
      - btnRrB:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Set(vB, IfError(Unrelate(gE.Contacts, gC); "ok", "ERR kind=" & Text(FirstError.Kind) & " msg=" & FirstError.Message)); Set(vBn, CountRows(Errors('Essais pp')))
            Text: ="B Unrelate (valide)"
            Width: =320
            X: =10
            Y: =130
      - btnRrC:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Set(vC, IfError(Unrelate(gE.Contacts, gC); "ok", "ERR kind=" & Text(FirstError.Kind) & " msg=" & FirstError.Message)); Set(vCn, CountRows(Errors('Essais pp')))
            Text: ="C Unrelate absent (IfError)"
            Width: =320
            X: =10
            Y: =190
      - btnRrD:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Set(vD, IfError(Relate(gE.Contacts, gC); "ok", "ERR kind=" & Text(FirstError.Kind) & " msg=" & FirstError.Message)); Set(vDn, CountRows(Errors('Essais pp')))
            Text: ="D Relate (restaure)"
            Width: =320
            X: =10
            Y: =250
      - btnRrA2:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Relate(gE.Contacts, gC)
            Text: ="A2 Relate présent (nu)"
            Width: =320
            X: =350
            Y: =70
      - btnRrC2:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Unrelate(gE.Contacts, gC)
            Text: ="C2 Unrelate absent (nu)"
            Width: =320
            X: =350
            Y: =190
      - btnRrE:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Set(gErrT, JSON(Errors('Essais pp'), JSONFormat.IgnoreUnsupportedTypes))
            Text: ="E Errors"
            Width: =320
            X: =350
            Y: =250
      - btnRrCopy:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({e: gE.Libellé, c: gC.lastname, n0: gN0, n: CountRows(LookUp('Essais pp', 'Essai pp' = gE.'Essai pp').Contacts), vA: vA, vAn: vAn, vB: vB, vBn: vBn, vC: vC, vCn: vCn, vD: vD, vDn: vDn, errT: gErrT}))
            Text: ="Copier"
            Width: =320
            X: =10
            Y: =330
      - btnNav5:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen5)
            Text: ="→ Screen5 images URL"
            Width: =300
            X: =700
            Y: =10
      - btnNav6:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen6)
            Text: ="→ Screen6 photo"
            Width: =300
            X: =700
            Y: =70
      - btnNav7:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen7)
            Text: ="→ Screen7 lookup"
            Width: =300
            X: =700
            Y: =130
      - btnSz:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({appW: App.Width, appH: App.Height, minW: App.MinScreenWidth, minH: App.MinScreenHeight, dW: App.DesignWidth, dH: App.DesignHeight, sW: Screen8.Width, sH: Screen8.Height, size: Screen8.Size}))
            Text: ="Tailles"
            Width: =300
            X: =700
            Y: =200
      - lblSz:
          Control: Label@2.5.1
          Properties:
            Text: ="W=" & Screen8.Width & " H=" & Screen8.Height & " appW=" & App.Width
            Width: =600
            X: =700
            Y: =260
      - rectRight:
          Control: Rectangle@2.3.0
          Properties:
            Fill: =RGBA(255, 0, 0, 1)
            Height: =40
            Width: =40
            X: =Screen8.Width - 40
      - rectBottom:
          Control: Rectangle@2.3.0
          Properties:
            Fill: =RGBA(0, 0, 255, 1)
            Height: =40
            Width: =40
            Y: =Screen8.Height - 40
      - btnNav9:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen9)
            Text: ="→ Screen9 GroupContainer"
            Width: =300
            X: =1030
            Y: =10
      - btnNav10:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen10)
            Text: ="→ Screen10 Gallery"
            Width: =300
            X: =1030
            Y: =70
      - btnNav11:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen11)
            Text: ="→ Screen11 Form"
            Width: =300
            X: =1030
            Y: =130
      - btnNav12:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen12)
            Text: ="→ Screen12 Classiques"
            Width: =300
            X: =1030
            Y: =190
      - btnNav13:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen13)
            Text: ="→ Screen13 Icônes"
            Width: =300
            X: =1030
            Y: =250
      - btnNav14:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Navigate(Screen14)
            Text: ="→ Screen14 DataTable"
            Width: =300
            X: =1030
            Y: =310
```

### Screen9 : GroupContainer

```yaml
Screens:
  Screen9:
    Properties:
      Fill: '=RGBA(234, 234, 234, 1)  '
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - cH:
          Control: GroupContainer@1.5.0
          Variant: AutoLayout
          Properties:
            Height: =100
            LayoutAlignItems: =gcCfg.ai
            LayoutDirection: =LayoutDirection.Horizontal
            LayoutGap: =gcCfg.gap
            LayoutJustifyContent: =gcCfg.jc
            LayoutOverflowX: =gcCfg.ox
            LayoutOverflowY: =gcCfg.ox
            LayoutWrap: =gcCfg.wrap
            PaddingLeft: =gcCfg.pad
            PaddingTop: =gcCfg.pad
            Width: =400
            X: =10
            Y: =10
          Children:
            - h1:
                Control: Rectangle@2.3.0
                Properties:
                  AlignInContainer: =gcCfg.aic1
                  FillPortions: =gcCfg.fp1
                  Height: =30
                  LayoutMinHeight: =gcCfg.minh
                  LayoutMinWidth: =gcCfg.minw
                  Width: =50
            - h2:
                Control: Rectangle@2.3.0
                Properties:
                  AlignInContainer: =gcCfg.aic2
                  FillPortions: =gcCfg.fp2
                  Height: =40
                  LayoutMinHeight: =gcCfg.minh
                  LayoutMinWidth: =gcCfg.minw
                  Width: =80
            - h3:
                Control: Rectangle@2.3.0
                Properties:
                  AlignInContainer: =gcCfg.aic3
                  FillPortions: =gcCfg.fp3
                  Height: =20
                  LayoutMinHeight: =gcCfg.minh
                  LayoutMinWidth: =gcCfg.minw
                  Width: =60
      - cV:
          Control: GroupContainer@1.5.0
          Variant: AutoLayout
          Properties:
            Height: =300
            LayoutAlignItems: =gcCfg.ai
            LayoutDirection: =LayoutDirection.Vertical
            LayoutGap: =gcCfg.gap
            LayoutJustifyContent: =gcCfg.jc
            LayoutOverflowX: =gcCfg.ox
            LayoutOverflowY: =gcCfg.ox
            LayoutWrap: =gcCfg.wrap
            PaddingLeft: =gcCfg.pad
            PaddingTop: =gcCfg.pad
            Width: =200
            X: =450
            Y: =10
          Children:
            - v1:
                Control: Rectangle@2.3.0
                Properties:
                  AlignInContainer: =gcCfg.aic1
                  FillPortions: =gcCfg.fp1
                  Height: =30
                  LayoutMinHeight: =gcCfg.minh
                  LayoutMinWidth: =gcCfg.minw
                  Width: =50
            - v2:
                Control: Rectangle@2.3.0
                Properties:
                  AlignInContainer: =gcCfg.aic2
                  FillPortions: =gcCfg.fp2
                  Height: =40
                  LayoutMinHeight: =gcCfg.minh
                  LayoutMinWidth: =gcCfg.minw
                  Width: =80
            - v3:
                Control: Rectangle@2.3.0
                Properties:
                  AlignInContainer: =gcCfg.aic3
                  FillPortions: =gcCfg.fp3
                  Height: =20
                  LayoutMinHeight: =gcCfg.minh
                  LayoutMinWidth: =gcCfg.minw
                  Width: =60
      - tmrGc:
          Control: Timer@2.1.0
          Properties:
            Duration: =300
            OnTimerEnd: |-
              =Set(gcPh, gcPh + 1); If(gcPh >= 3, Collect(colGc, {i: gcI, n: gcCfg.n, h: h1.X & "," & h1.Y & "," & h1.Width & "," & h1.Height & ";" & h2.X & "," & h2.Y & "," & h2.Width & "," & h2.Height & ";" & h3.X & "," & h3.Y & "," & h3.Width & "," & h3.Height, v: v1.X & "," & v1.Y & "," & v1.Width & "," & v1.Height & ";" & v2.X & "," & v2.Y & "," & v2.Width & "," & v2.Height & ";" & v3.X & "," & v3.Y & "," & v3.Width & "," & v3.Height}); Set(gcPh, 0); Set(gcI, gcI + 1); If(gcI > CountRows(cfgs), Set(runGc, false), Set(gcCfg, Index(cfgs, gcI))))
            Repeat: =runGc
            Start: =runGc
            X: =700
            Y: =10
      - btnGcGo:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =ClearCollect(cfgs, {n: "base", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "jcCenter", jc: LayoutJustifyContent.Center, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "jcEnd", jc: LayoutJustifyContent.End, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "jcSpaceBetween", jc: LayoutJustifyContent.SpaceBetween, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "aiCenter", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Center, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "aiEnd", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.End, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "aiStretch", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Stretch, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "gap10 pad5", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 10, wrap: false, ox: LayoutOverflow.Hide, pad: 5, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "fp 0 1 0", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 1, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "fp 1 2 0", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 1, fp2: 2, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "fp 0 1 0 min0", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 1, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 0, minh: 0}, {n: "fp 1 1 1", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 1, fp2: 1, fp3: 1, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "fp 1 1 1 min0", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 1, fp2: 1, fp3: 1, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 0, minh: 0}, {n: "aiStretch aic S C E", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Stretch, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.Start, aic2: AlignInContainer.Center, aic3: AlignInContainer.End, minw: 150, minh: 100}, {n: "aiCenter aic T D S", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Center, gap: 0, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.Stretch, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.Start, minw: 150, minh: 100}, {n: "wrap fp 1 1 1", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: true, ox: LayoutOverflow.Hide, pad: 0, fp1: 1, fp2: 1, fp3: 1, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "wrap fp0", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: true, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "scroll fp 1 1 1", jc: LayoutJustifyContent.Start, ai: LayoutAlignItems.Start, gap: 0, wrap: false, ox: LayoutOverflow.Scroll, pad: 0, fp1: 1, fp2: 1, fp3: 1, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}, {n: "jcCenter gap10", jc: LayoutJustifyContent.Center, ai: LayoutAlignItems.Start, gap: 10, wrap: false, ox: LayoutOverflow.Hide, pad: 0, fp1: 0, fp2: 0, fp3: 0, aic1: AlignInContainer.SetByContainer, aic2: AlignInContainer.SetByContainer, aic3: AlignInContainer.SetByContainer, minw: 150, minh: 100}); Clear(colGc); Set(gcI, 1); Set(gcPh, 0); Set(gcCfg, First(cfgs)); Set(runGc, true)
            Text: ="Go"
            X: =700
            Y: =80
      - btnGcCopy:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Copy(JSON(colGc))
            Text: ="Copier"
            X: =700
            Y: =140
      - btnGcStep:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =If(IsBlank(gcI) || gcI >= CountRows(cfgs), Set(gcI, 1), Set(gcI, gcI + 1)); Set(gcCfg, Index(cfgs, gcI))
            Text: ="Pas " & gcI
            X: =700
            Y: =200
      - btnGcRead:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: =Copy(gcCfg.n & " | H " & h1.X & "," & h1.Y & "," & h1.Width & "," & h1.Height & ";" & h2.X & "," & h2.Y & "," & h2.Width & "," & h2.Height & ";" & h3.X & "," & h3.Y & "," & h3.Width & "," & h3.Height & " | V " & v1.X & "," & v1.Y & "," & v1.Width & "," & v1.Height & ";" & v2.X & "," & v2.Y & "," & v2.Width & "," & v2.Height & ";" & v3.X & "," & v3.Y & "," & v3.Width & "," & v3.Height)
            Text: ="Lire"
            X: =700
            Y: =260
      - lblGcLive:
          Control: Label@2.5.1
          Properties:
            Text: =gcCfg.n & " | H " & h1.X & "," & h1.Y & "," & h1.Width & "," & h1.Height & ";" & h2.X & "," & h2.Y & "," & h2.Width & "," & h2.Height & ";" & h3.X & "," & h3.Y & "," & h3.Width & "," & h3.Height
            Width: =1300
            X: =10
            Y: =420
      - Container1:
          Control: GroupContainer@1.5.0
          Variant: ManualLayout
          Properties:
            X: =40
            Y: =40
      - Container2:
          Control: GroupContainer@1.5.0
          Variant: AutoLayout
          Properties:
            LayoutAlignItems: =LayoutAlignItems.Center
            LayoutDirection: =LayoutDirection.Horizontal
            PaddingBottom: =8
            PaddingLeft: =8
            PaddingRight: =8
            PaddingTop: =8
            X: =60
            Y: =60
      - Label2:
          Control: Label@2.5.1
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            Font: =Font.'Open Sans'
            X: =100
            Y: =100
      - Container3:
          Control: GroupContainer@1.5.0
          Variant: AutoLayout
          Properties:
            LayoutAlignItems: =LayoutAlignItems.Center
            LayoutDirection: =LayoutDirection.Vertical
            PaddingBottom: =8
            PaddingLeft: =8
            PaddingRight: =8
            PaddingTop: =8
            X: =120
            Y: =120
      - Container4:
          Control: GroupContainer@1.5.0
          Variant: GridLayout
          Properties:
            X: =160
            Y: =160
      - gGrid:
          Control: GroupContainer@1.5.0
          Variant: GridLayout
          Properties:
            Width: =400
            X: =800
            Y: =450
          Children:
            - gR1:
                Control: Rectangle@2.3.0
                Properties:
                  Height: =30
                  Width: =50
            - gR2:
                Control: Rectangle@2.3.0
                Properties:
                  Height: =30
                  Width: =50
            - gR3:
                Control: Rectangle@2.3.0
                Properties:
                  Height: =30
                  Width: =50
      - btnGrid:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({g: {cols: gGrid.LayoutGridColumns, rows: gGrid.LayoutGridRows, gap: gGrid.LayoutGap, cmw: gGrid.LayoutGridColumnMinWidth, rmh: gGrid.LayoutGridRowMinHeight, pt: gGrid.PaddingTop, w: gGrid.Width, h: gGrid.Height}, r: [[gR1.X, gR1.Y, gR1.Width, gR1.Height], [gR2.X, gR2.Y, gR2.Width, gR2.Height], [gR3.X, gR3.Y, gR3.Width, gR3.Height]]}))
            Text: ="Grille"
            X: =800
            Y: =680
      - gGrid2:
          Control: GroupContainer@1.5.0
          Variant: GridLayout
          Properties:
            Width: =400
            X: =800
            Y: =10
          Children:
            - gP1:
                Control: Rectangle@2.3.0
                Properties:
                  LayoutGridColumnEnd: =4
                  LayoutGridColumnStart: =2
                  LayoutGridRowEnd: =3
                  LayoutGridRowStart: =2
            - gP2:
                Control: Rectangle@2.3.0
                Properties:
                  Height: =30
                  Width: =50
            - gP3:
                Control: Rectangle@2.3.0
                Properties:
                  LayoutGridColumnStart: =1
      - btnGrid2:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({p: [[gP1.X, gP1.Y, gP1.Width, gP1.Height, gP1.LayoutGridColumnStart, gP1.LayoutGridColumnEnd], [gP2.X, gP2.Y, gP2.Width, gP2.Height, gP2.LayoutGridColumnStart, gP2.LayoutGridColumnEnd, gP2.LayoutGridRowStart, gP2.LayoutGridRowEnd, gP2.LayoutMaxWidth, gP2.LayoutMinWidth], [gP3.X, gP3.Y, gP3.Width, gP3.Height]]}))
            Text: ="Grille2"
            X: =800
            Y: =220
      - btnGrid3:
          Control: Classic/Button@2.2.0
          Properties:
            OnSelect: |-
              =Copy(JSON({p: [[gP1.X, gP1.Y, gP1.Width, gP1.Height], [gP2.X, gP2.Y, gP2.Width, gP2.Height], [gP3.X, gP3.Y, gP3.Width, gP3.Height]]}))
            Text: ="Grille3"
            X: =1100
            Y: =220
```

### Screen10 : Gallery

```yaml
Screens:
  Screen10:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - galA:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Height: =400
            Items: =AddColumns(Sequence(Coalesce(gN, 50)), t, "Ligne " & Value)
            OnSelect: |-
              =Collect(colEv, {s: "gal", v: galA.Selected.Value})
            Width: =300
            X: =10
            Y: =10
          Children:
            - lblA:
                Control: Label@2.5.1
                Properties:
                  Height: =30
                  Text: =ThisItem.t
                  Width: =200
            - btnA:
                Control: Classic/Button@2.2.0
                Properties:
                  Height: =30
                  OnSelect: |-
                    =Collect(colEv, {s: "child", v: ThisItem.Value, sel: galA.Selected.Value})
                  Text: ="b" & ThisItem.Value
                  Width: =60
                  X: =200
      - galB:
          Control: Gallery@2.15.0
          Variant: Vertical
          Properties:
            Default: =First(Filter(AddColumns(Sequence(50), t, "Ligne " & Value), Value = 5))
            Height: =200
            Items: =AddColumns(Sequence(50), t, "Ligne " & Value)
            Width: =200
            X: =320
            Y: =10
          Children:
            - lblB:
                Control: Label@2.5.1
                Properties:
                  Text: =ThisItem.t
      - galH:
          Control: Gallery@2.15.0
          Variant: Horizontal
          Properties:
            Height: =190
            Items: =Sequence(10)
            Width: =400
            X: =320
            Y: =220
          Children:
            - lblH:
                Control: Label@2.5.1
                Properties:
                  Text: =ThisItem.Value
      - galF:
          Control: Gallery@2.15.0
          Variant: BrowseLayout_Flexible_SocialFeed_ver5.0
          Properties:
            Height: =400
            Items: =AddColumns(Sequence(4), txt, Concat(Sequence(Value * 12), "mot ", ""))
            Width: =320
            X: =740
            Y: =10
          Children:
            - lblF:
                Control: Label@2.5.1
                Properties:
                  AutoHeight: =true
                  Text: =ThisItem.txt
                  Width: =280
            - btnF:
                Control: Classic/Button@2.2.0
                Properties:
                  Height: =24
                  OnSelect: |-
                    =Collect(colF, {v: ThisItem.Value, lh: lblF.Height, th: Parent.TemplateHeight, bY: Self.Y})
                  Text: ="f" & ThisItem.Value
                  Width: =60
                  Y: =lblF.Y + lblF.Height
      - btnG40:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(gN, 40)
            Text: ="Items 40"
            Width: =150
            X: =1100
            Y: =10
      - btnG50:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(gN, 50)
            Text: ="Items 50"
            Width: =150
            X: =1100
            Y: =50
      - btnG10:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(gN, 10)
            Text: ="Items 10"
            Width: =150
            X: =1100
            Y: =90
      - btnGClr:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Clear(colEv); Clear(colF)
            Text: ="Vider ev"
            Width: =150
            X: =1100
            Y: =130
      - btnGCopy:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({a: {ts: galA.TemplateSize, tp: galA.TemplatePadding, sb: galA.ShowScrollbar, sn: galA.ShowNavigation, ns: galA.NavigationStep, tr: Text(galA.Transition), wc: galA.WrapCount, th: galA.TemplateHeight, tw: galA.TemplateWidth, sel: galA.Selected.Value, selBlank: IsBlank(galA.Selected), cnt: galA.AllItemsCount, nAll: CountRows(galA.AllItems), vi: galA.VisibleIndex}, b: {sel: galB.Selected.Value, ts: galB.TemplateSize}, h: {ts: galH.TemplateSize, tp: galH.TemplatePadding, th: galH.TemplateHeight, tw: galH.TemplateWidth, sb: galH.ShowScrollbar, wc: galH.WrapCount}, f: {ts: galF.TemplateSize, th: galF.TemplateHeight, sel: galF.Selected.Value}, ev: colEv, cf: colF}))
            Text: ="Copier"
            Width: =150
            X: =1100
            Y: =170
      - btnC1:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({ts: galA.TemplateSize, tp: galA.TemplatePadding, sb: galA.ShowScrollbar, sn: galA.ShowNavigation, ns: galA.NavigationStep, tr: Text(galA.Transition), wc: galA.WrapCount, th: galA.TemplateHeight, tw: galA.TemplateWidth, sel: galA.Selected.Value, selBlank: IsBlank(galA.Selected), nAll: CountRows(galA.AllItems), bsel: galB.Selected.Value, hts: galH.TemplateSize, htp: galH.TemplatePadding, hth: galH.TemplateHeight, htw: galH.TemplateWidth, hwc: galH.WrapCount, fts: galF.TemplateSize, fth: galF.TemplateHeight, ev: colEv, cf: colF}))
            Text: ="C1"
            Width: =150
            X: =1100
            Y: =220
      - btnC2:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({cnt: galA.AllItemsCount}))
            Text: ="C2"
            Width: =150
            X: =1100
            Y: =260
      - btnC3:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({vi: galA.VisibleIndex}))
            Text: ="C3"
            Width: =150
            X: =1100
            Y: =300
      - btnC4:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({ts: galA.TemplateSize, tp: galA.TemplatePadding, sb: galA.ShowScrollbar, sn: galA.ShowNavigation, ns: galA.NavigationStep, wc: galA.WrapCount, th: galA.TemplateHeight, tw: galA.TemplateWidth, sel: galA.Selected.Value, selBlank: IsBlank(galA.Selected), nAll: CountRows(galA.AllItems), cnt: galA.AllItemsCount, vi: galA.VisibleIndex, bsel: galB.Selected.Value, bvi: galB.VisibleIndex, hts: galH.TemplateSize, htp: galH.TemplatePadding, hth: galH.TemplateHeight, htw: galH.TemplateWidth, hwc: galH.WrapCount, fts: galF.TemplateSize, fth: galF.TemplateHeight, fsel: galF.Selected.Value}))
            Text: ="C4"
            Width: =100
            X: =1260
            Y: =10
      - btnC5:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(Text(galA.Transition))
            Text: ="C5"
            Width: =100
            X: =1260
            Y: =50
      - btnC6:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(JSON(colEv))
            Text: ="C6"
            Width: =100
            X: =1260
            Y: =90
      - btnC7:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(JSON(colF))
            Text: ="C7"
            Width: =100
            X: =1260
            Y: =130
      - lp0:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.ts=" & galA.TemplateSize
            Width: =700
            X: =10
            Y: =420
      - lp1:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.tp=" & galA.TemplatePadding
            Width: =700
            X: =10
            Y: =433
      - lp2:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.sb=" & galA.ShowScrollbar
            Width: =700
            X: =10
            Y: =446
      - lp3:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.sn=" & galA.ShowNavigation
            Width: =700
            X: =10
            Y: =459
      - lp4:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.ns=" & galA.NavigationStep
            Width: =700
            X: =10
            Y: =472
      - lp5:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.tr=" & galA.Transition
            Width: =700
            X: =10
            Y: =485
      - lp6:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.wc=" & galA.WrapCount
            Width: =700
            X: =10
            Y: =498
      - lp7:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.th=" & galA.TemplateHeight
            Width: =700
            X: =10
            Y: =511
      - lp8:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.tw=" & galA.TemplateWidth
            Width: =700
            X: =10
            Y: =524
      - lp9:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.sel=" & galA.Selected.Value
            Width: =700
            X: =10
            Y: =537
      - lp10:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.selBlank=" & IsBlank(galA.Selected)
            Width: =700
            X: =10
            Y: =550
      - lp11:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.cnt=" & galA.AllItemsCount
            Width: =700
            X: =10
            Y: =563
      - lp12:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="a.vi=" & galA.VisibleIndex
            Width: =700
            X: =10
            Y: =576
      - lp13:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="b.sel=" & galB.Selected.Value
            Width: =700
            X: =10
            Y: =589
      - lp14:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="b.vi=" & galB.VisibleIndex
            Width: =700
            X: =10
            Y: =602
      - lp15:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.ts=" & galH.TemplateSize
            Width: =700
            X: =10
            Y: =615
      - lp16:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.tp=" & galH.TemplatePadding
            Width: =700
            X: =10
            Y: =628
      - lp17:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.th=" & galH.TemplateHeight
            Width: =700
            X: =10
            Y: =641
      - lp18:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.tw=" & galH.TemplateWidth
            Width: =700
            X: =10
            Y: =654
      - lp19:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="h.wc=" & galH.WrapCount
            Width: =700
            X: =10
            Y: =667
      - lp20:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="f.ts=" & galF.TemplateSize
            Width: =700
            X: =10
            Y: =680
      - lp21:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="f.th=" & galF.TemplateHeight
            Width: =700
            X: =10
            Y: =693
      - lp22:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="f.sel=" & galF.Selected.Value
            Width: =700
            X: =10
            Y: =706
      - lp23:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="ev=" & Concat(colEv, s & ":" & v & "/" & sel, " ")
            Width: =700
            X: =10
            Y: =719
      - lp24:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="cf=" & Concat(colF, v & ":" & lh & "/" & th & "/" & bY, " ")
            Width: =700
            X: =10
            Y: =732
      - lp25:
          Control: Label@2.5.1
          Properties:
            Height: =13
            Size: =8
            Text: ="gN=" & gN
            Width: =700
            X: =10
            Y: =745
      - btnLp:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy(lp0.Text & " | " & lp1.Text & " | " & lp2.Text & " | " & lp3.Text & " | " & lp4.Text & " | " & lp5.Text & " | " & lp6.Text & " | " & lp7.Text & " | " & lp8.Text & " | " & lp9.Text & " | " & lp10.Text & " | " & lp11.Text & " | " & lp12.Text & " | " & lp13.Text & " | " & lp14.Text & " | " & lp15.Text & " | " & lp16.Text & " | " & lp17.Text & " | " & lp18.Text & " | " & lp19.Text & " | " & lp20.Text & " | " & lp21.Text & " | " & lp22.Text & " | " & lp23.Text & " | " & lp24.Text & " | " & lp25.Text)
            Text: ="LP"
            Width: =100
            X: =1260
            Y: =170
      - btnCnt:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Copy("essais=" & CountRows('Essais pp') & " contacts=" & CountRows(Contacts) & " projets=" & CountRows('Projets pp') & " taches=" & CountRows('Tâches pp'))
            Text: ="Compter"
            Width: =100
            X: =1260
            Y: =220
```

### Screen11 : Form / DataCard

```yaml
Screens:
  Screen11:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - Form1:
          Control: Form@2.4.4
          Variant: Classic
          Layout: Vertical
          Properties:
            BorderColor: =RGBA(89, 0, 0, 1)
            DataSource: "='Tâches pp' "
            Item: =gItem
            OnFailure: |-
              =Collect(colFs, {e: "failure", mode: Text(Form1.Mode), ls: Form1.Error})
            OnReset: |-
              =Collect(colFs, {e: "reset", mode: Text(Form1.Mode), ls: ""})
            OnSuccess: |-
              =Collect(colFs, {e: "success", mode: Text(Form1.Mode), ls: Form1.LastSubmit.Titre})
            X: =40
            Y: =40
          Children:
            - Projet_DataCard1:
                Control: TypedDataCard@1.0.7
                Variant: ClassicComboBoxEdit
                IsLocked: true
                Properties:
                  BorderColor: =RGBA(89, 0, 0, 1)
                  DataField: ="pptst_Projet"
                  Default: =ThisItem.Projet
                  DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,pptst_Projet)
                  Required: =false
                  Update: =DataCardValue1.Selected
                  Width: =266
                  X: =0
                  Y: =0
                Children:
                  - DataCardKey1:
                      Control: Label@2.5.1
                      MetadataKey: FieldName
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =34
                        Text: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        Wrap: =false
                        X: =30
                        Y: =10
                  - DataCardValue1:
                      Control: Classic/ComboBox@2.4.0
                      MetadataKey: FieldValue
                      Properties:
                        BorderColor: =If(IsBlank(Parent.Error), Parent.BorderColor, Color.Red)
                        ChevronBackground: =RGBA(164, 38, 44, 1)
                        ChevronFill: =RGBA(255, 255, 255, 1)
                        ChevronHoverBackground: =ColorFade(RGBA(164, 38, 44, 1), -20%)
                        ChevronHoverFill: =RGBA(255, 255, 255, 1)
                        DefaultSelectedItems: =Parent.Default
                        DisplayMode: =Parent.DisplayMode
                        Font: =Font.'Open Sans'
                        HoverFill: =RGBA(222, 179, 184, 1)
                        Items: =Choices([@'Tâches pp'].pptst_Projet)
                        PaddingLeft: =If(Self.DisplayMode = DisplayMode.Edit, 5, 0)
                        PressedColor: =RGBA(255, 255, 255, 1)
                        PressedFill: =RGBA(89, 0, 0, 1)
                        SelectMultiple: =false
                        SelectionColor: =RGBA(255, 255, 255, 1)
                        SelectionFill: =RGBA(164, 38, 44, 1)
                        Tooltip: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardKey1.Y + DataCardKey1.Height + 5
                  - ErrorMessage1:
                      Control: Label@2.5.1
                      MetadataKey: ErrorMessage
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(168, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        FontWeight: =FontWeight.Semibold
                        Height: =10
                        Live: =Live.Assertive
                        PaddingBottom: =0
                        PaddingLeft: =0
                        PaddingRight: =0
                        PaddingTop: =0
                        Size: =14
                        Text: =Parent.Error
                        Visible: =Parent.DisplayMode=DisplayMode.Edit
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardValue1.Y + DataCardValue1.Height
                  - StarVisible1:
                      Control: Label@2.5.1
                      MetadataKey: FieldRequired
                      Properties:
                        Align: =Align.Center
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =DataCardKey1.Height
                        Text: ="*"
                        Visible: =And(Parent.Required, Parent.DisplayMode=DisplayMode.Edit)
                        Width: =30
                        Wrap: =false
                        Y: =DataCardKey1.Y
            - Version Number_DataCard1:
                Control: TypedDataCard@1.0.7
                Variant: ClassicTextualView
                IsLocked: true
                Properties:
                  BorderColor: =RGBA(89, 0, 0, 1)
                  DataField: ="versionnumber"
                  Default: =ThisItem.'Version Number'
                  DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,versionnumber)
                  Required: =false
                  Width: =266
                  X: =1
                  Y: =0
                Children:
                  - DataCardKey2:
                      Control: Label@2.5.1
                      MetadataKey: FieldName
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =34
                        Text: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        Wrap: =false
                        X: =30
                        Y: =10
                  - DataCardValue2:
                      Control: Label@2.5.1
                      MetadataKey: FieldValue
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(89, 0, 0, 1)
                        DisplayMode: =Parent.DisplayMode
                        Font: =Font.'Open Sans'
                        Height: =27
                        PaddingLeft: =0
                        PaddingRight: =0
                        PaddingTop: =0
                        Text: =Parent.Default
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardKey2.Y + DataCardKey2.Height + 5
            - Titre_DataCard1:
                Control: TypedDataCard@1.0.7
                Variant: ClassicTextualEdit
                IsLocked: true
                Properties:
                  BorderColor: =RGBA(89, 0, 0, 1)
                  DataField: ="pptst_titre"
                  Default: =ThisItem.Titre
                  DisplayName: =DataSourceInfo([@'Tâches pp'],DataSourceInfo.DisplayName,pptst_titre)
                  MaxLength: =DataSourceInfo([@'Tâches pp'], DataSourceInfo.MaxLength, pptst_titre)
                  Required: =true
                  Update: =DataCardValue3.Text
                  Width: =266
                  X: =2
                  Y: =0
                Children:
                  - DataCardKey3:
                      Control: Label@2.5.1
                      MetadataKey: FieldName
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =34
                        Text: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        Wrap: =false
                        X: =30
                        Y: =10
                  - DataCardValue3:
                      Control: Classic/TextInput@2.3.2
                      MetadataKey: FieldValue
                      Properties:
                        BorderColor: =If(IsBlank(Parent.Error), Parent.BorderColor, Color.Red)
                        Default: =Parent.Default
                        DelayOutput: =true
                        DisplayMode: =Parent.DisplayMode
                        Font: =Font.'Open Sans'
                        HoverBorderColor: =RGBA(89, 0, 0, 1)
                        HoverFill: =RGBA(222, 179, 184, 1)
                        MaxLength: =Parent.MaxLength
                        PaddingLeft: =5
                        RadiusBottomLeft: =0
                        RadiusBottomRight: =0
                        RadiusTopLeft: =0
                        RadiusTopRight: =0
                        Tooltip: =Parent.DisplayName
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardKey3.Y + DataCardKey3.Height + 5
                  - ErrorMessage2:
                      Control: Label@2.5.1
                      MetadataKey: ErrorMessage
                      Properties:
                        AutoHeight: =true
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(168, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        FontWeight: =FontWeight.Semibold
                        Height: =10
                        Live: =Live.Assertive
                        PaddingBottom: =0
                        PaddingLeft: =0
                        PaddingRight: =0
                        PaddingTop: =0
                        Size: =14
                        Text: =Parent.Error
                        Visible: =Parent.DisplayMode=DisplayMode.Edit
                        Width: =Parent.Width - 60
                        X: =30
                        Y: =DataCardValue3.Y + DataCardValue3.Height
                  - StarVisible2:
                      Control: Label@2.5.1
                      MetadataKey: FieldRequired
                      Properties:
                        Align: =Align.Center
                        BorderColor: =RGBA(0, 0, 0, 1)
                        Color: =RGBA(89, 0, 0, 1)
                        Font: =Font.'Open Sans'
                        Height: =DataCardKey3.Height
                        Text: ="*"
                        Visible: =And(Parent.Required, Parent.DisplayMode=DisplayMode.Edit)
                        Width: =30
                        Wrap: =false
                        Y: =DataCardKey3.Y
      - fp0:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="mode=" & Text(Form1.Mode)
            Width: =460
            X: =900
            Y: =10
      - fp1:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="dm=" & Text(Form1.DisplayMode)
            Width: =460
            X: =900
            Y: =24
      - fp2:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="valid=" & Form1.Valid
            Width: =460
            X: =900
            Y: =38
      - fp3:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="unsaved=" & Form1.Unsaved
            Width: =460
            X: =900
            Y: =52
      - fp4:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="error=" & Form1.Error
            Width: =460
            X: =900
            Y: =66
      - fp5:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="errkind=" & Text(Form1.ErrorKind)
            Width: =460
            X: =900
            Y: =80
      - fp6:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="ls=" & Form1.LastSubmit.Titre
            Width: =460
            X: =900
            Y: =94
      - fp7:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="upd=" & Form1.Updates.Titre
            Width: =460
            X: =900
            Y: =108
      - fp8:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="cols=?"
            Width: =460
            X: =900
            Y: =122
      - fp9:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="fw=" & Form1.Width
            Width: =460
            X: =900
            Y: =136
      - fp10:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="fh=" & Form1.Height
            Width: =460
            X: =900
            Y: =150
      - fp11:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="c1=" & Projet_DataCard1.X & "," & Projet_DataCard1.Y & "," & Projet_DataCard1.Width & "," & Projet_DataCard1.Height
            Width: =460
            X: =900
            Y: =164
      - fp12:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="c2=" & 'Version Number_DataCard1'.X & "," & 'Version Number_DataCard1'.Y & "," & 'Version Number_DataCard1'.Width & "," & 'Version Number_DataCard1'.Height
            Width: =460
            X: =900
            Y: =178
      - fp13:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="c3=" & Titre_DataCard1.X & "," & Titre_DataCard1.Y & "," & Titre_DataCard1.Width & "," & Titre_DataCard1.Height
            Width: =460
            X: =900
            Y: =192
      - fp14:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.req=" & Titre_DataCard1.Required
            Width: =460
            X: =900
            Y: =206
      - fp15:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.valid=" & Titre_DataCard1.Valid
            Width: =460
            X: =900
            Y: =220
      - fp16:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.err=" & Titre_DataCard1.Error
            Width: =460
            X: =900
            Y: =234
      - fp17:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.dm=" & Text(Titre_DataCard1.DisplayMode)
            Width: =460
            X: =900
            Y: =248
      - fp18:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.val=" & DataCardValue3.Text
            Width: =460
            X: =900
            Y: =262
      - fp19:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.errmsg=" & ErrorMessage2.Text
            Width: =460
            X: =900
            Y: =276
      - fp20:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.errvis=" & ErrorMessage2.Visible
            Width: =460
            X: =900
            Y: =290
      - fp21:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.star=" & StarVisible2.Visible
            Width: =460
            X: =900
            Y: =304
      - fp22:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="t.inputdm=" & Text(DataCardValue3.DisplayMode)
            Width: =460
            X: =900
            Y: =318
      - fp23:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="p.cbdm=" & Text(DataCardValue1.DisplayMode)
            Width: =460
            X: =900
            Y: =332
      - fp24:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="ev=" & Concat(colFs, e & ":" & mode & ":" & ls, " ")
            Width: =460
            X: =900
            Y: =346
      - fp25:
          Control: Label@2.5.1
          Properties:
            Height: =14
            Size: =8
            Text: ="item=" & gItem.Titre
            Width: =460
            X: =900
            Y: =360
      - bNew:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =NewForm(Form1)
            Size: =10
            Text: ="NewForm"
            Width: =95
            X: =700
            Y: =400
      - bEdit:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =EditForm(Form1)
            Size: =10
            Text: ="EditForm"
            Width: =95
            X: =800
            Y: =400
      - bView:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =ViewForm(Form1)
            Size: =10
            Text: ="ViewForm"
            Width: =95
            X: =700
            Y: =440
      - bSubmit:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =SubmitForm(Form1)
            Size: =10
            Text: ="SubmitForm"
            Width: =95
            X: =800
            Y: =440
      - bReset:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =ResetForm(Form1)
            Size: =10
            Text: ="ResetForm"
            Width: =95
            X: =700
            Y: =480
      - bItem:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Set(gItem, First('Tâches pp'))
            Size: =10
            Text: ="Item=First"
            Width: =95
            X: =800
            Y: =480
      - bCols1:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Set(gCols, 1)
            Size: =10
            Text: ="Cols 1"
            Width: =95
            X: =700
            Y: =520
      - bCols2:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Set(gCols, 2)
            Size: =10
            Text: ="Cols 2"
            Width: =95
            X: =800
            Y: =520
      - bClr:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Clear(colFs)
            Size: =10
            Text: ="Vider ev"
            Width: =95
            X: =700
            Y: =560
      - bFp:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =34
            OnSelect: =Copy(fp0.Text & " | " & fp1.Text & " | " & fp2.Text & " | " & fp3.Text & " | " & fp4.Text & " | " & fp5.Text & " | " & fp6.Text & " | " & fp7.Text & " | " & fp8.Text & " | " & fp9.Text & " | " & fp10.Text & " | " & fp11.Text & " | " & fp12.Text & " | " & fp13.Text & " | " & fp14.Text & " | " & fp15.Text & " | " & fp16.Text & " | " & fp17.Text & " | " & fp18.Text & " | " & fp19.Text & " | " & fp20.Text & " | " & fp21.Text & " | " & fp22.Text & " | " & fp23.Text & " | " & fp24.Text & " | " & fp25.Text
            Size: =10
            Text: ="FP"
            Width: =95
            X: =800
            Y: =560
```

### Screen12 : Classiques restants

```yaml
Screens:
  Screen12:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - cDD:
          Control: Classic/DropDown@2.3.1
          Properties:
            Items: =["a", "b", "c"]
            Items.Value: =Value
            OnChange: =Set(nDD, nDD + 1)
            X: =10
            Y: =10
      - cCB:
          Control: Classic/CheckBox@2.1.0
          Properties:
            OnCheck: =Set(nCBon, nCBon + 1)
            OnUncheck: =Set(nCBoff, nCBoff + 1)
            X: =10
            Y: =60
      - cTG:
          Control: Classic/Toggle@2.1.0
          Properties:
            OnChange: =Set(nTG, nTG + 1)
            OnCheck: =Set(nTGon, nTGon + 1)
            OnUncheck: =Set(nTGoff, nTGoff + 1)
            X: =10
            Y: =110
      - cRD:
          Control: Classic/Radio@2.3.0
          Properties:
            Items: =["x", "y", "z"]
            Items.Value: =Value
            OnChange: =Set(nRD, nRD + 1)
            X: =10
            Y: =160
      - cSL:
          Control: Classic/Slider@2.1.0
          Properties:
            OnChange: =Set(nSL, nSL + 1)
            X: =10
            Y: =290
      - cDP:
          Control: Classic/DatePicker@2.6.0
          Properties:
            OnChange: =Set(nDP, nDP + 1)
            X: =10
            Y: =350
      - cCMB:
          Control: Classic/ComboBox@2.4.0
          Properties:
            Items: =["p", "q", "r"]
            OnChange: =Set(nCMB, nCMB + 1)
            X: =10
            Y: =410
      - cRT:
          Control: Rating@2.1.0
          Properties:
            OnChange: =Set(nRT, nRT + 1)
            X: =350
            Y: =10
      - cLB:
          Control: ListBox@2.2.0
          Properties:
            Items: =["l1", "l2", "l3"]
            Items.Value: =Value
            OnChange: =Set(nLB, nLB + 1)
            X: =350
            Y: =60
      - cTM:
          Control: Timer@2.1.0
          Properties:
            OnTimerEnd: =Set(nTMe, nTMe + 1)
            OnTimerStart: =Set(nTMs, nTMs + 1)
            X: =350
            Y: =200
      - cHT:
          Control: HtmlViewer@2.1.0
          Properties:
            HtmlText: ="<p>par <b>gras</b> <i>it</i> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='https://upload.wikimedia.org/wikipedia/commons/4/47/PNG_transparency_demonstration_1.png' width='40'>"
            X: =350
            Y: =260
      - cCI:
          Control: Circle@2.3.0
          Properties:
            X: =700
            Y: =10
      - cAR:
          Control: Arrow@2.3.0
          Properties:
            X: =700
            Y: =120
      - lc0:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="DD " & "sel=" & cDD.Selected.Value & " st=" & cDD.SelectedText.Value & " n=" & nDD & " w=" & cDD.Width & " h=" & cDD.Height & " sz=" & cDD.Size
            Width: =660
            X: =700
            Y: =250
      - lc1:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CB " & "val=" & cCB.Value & " txt=" & cCB.Text & " n=" & nCBon & "/" & nCBoff & " w=" & cCB.Width & " h=" & cCB.Height & " cs=" & cCB.CheckboxSize & " sz=" & cCB.Size
            Width: =660
            X: =700
            Y: =278
      - lc2:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="TG " & "val=" & cTG.Value & " tt=" & cTG.TrueText & " ft=" & cTG.FalseText & " n=" & nTG & "/" & nTGon & "/" & nTGoff & " w=" & cTG.Width & " h=" & cTG.Height & " sv=" & cTG.ShowLabel
            Width: =660
            X: =700
            Y: =306
      - lc3:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="RD " & "sel=" & cRD.Selected.Value & " def=" & cRD.Default & " lay=" & Text(cRD.Layout) & " rs=" & cRD.RadioSize & " n=" & nRD & " w=" & cRD.Width & " h=" & cRD.Height & " sz=" & cRD.Size
            Width: =660
            X: =700
            Y: =334
      - lc4:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="SL " & "val=" & cSL.Value & " min=" & cSL.Min & " max=" & cSL.Max & " lay=" & Text(cSL.Layout) & " sv=" & cSL.ShowValue & " n=" & nSL & " w=" & cSL.Width & " h=" & cSL.Height
            Width: =660
            X: =700
            Y: =362
      - lc5:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="DP " & "sd=" & cDP.SelectedDate & " fmt=" & cDP.Format & " ie=" & cDP.IsEditable & " n=" & nDP & " w=" & cDP.Width & " h=" & cDP.Height
            Width: =660
            X: =700
            Y: =390
      - lc6:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CMB " & "sel=" & cCMB.Selected.Value & " n2=" & CountRows(cCMB.SelectedItems) & " n=" & nCMB & " w=" & cCMB.Width & " h=" & cCMB.Height
            Width: =660
            X: =700
            Y: =418
      - lc7:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="RT " & "val=" & cRT.Value & " max=" & cRT.Max & " def=" & cRT.Default & " n=" & nRT & " w=" & cRT.Width & " h=" & cRT.Height
            Width: =660
            X: =700
            Y: =446
      - lc8:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="LB " & "sel=" & cLB.Selected.Value & " n2=" & CountRows(cLB.SelectedItems) & " sm=" & cLB.SelectMultiple & " n=" & nLB & " w=" & cLB.Width & " h=" & cLB.Height
            Width: =660
            X: =700
            Y: =474
      - lc9:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="TM " & "val=" & cTM.Value & " dur=" & cTM.Duration & " rep=" & cTM.Repeat & " as=" & cTM.AutoStart & " ap=" & cTM.AutoPause & " txt=" & cTM.Text & " s/e=" & nTMs & "/" & nTMe & " w=" & cTM.Width & " h=" & cTM.Height
            Width: =660
            X: =700
            Y: =502
      - lc10:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="HT " & "w=" & cHT.Width & " h=" & cHT.Height & " sz=" & cHT.Size
            Width: =660
            X: =700
            Y: =530
      - lc11:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="CI " & "w=" & cCI.Width & " h=" & cCI.Height & " fill=" & JSON(cCI.Fill)
            Width: =660
            X: =700
            Y: =558
      - lc12:
          Control: Label@2.5.1
          Properties:
            Height: =28
            Size: =8
            Text: ="AR " & "w=" & cAR.Width & " h=" & cAR.Height & " fill=" & JSON(cAR.Fill)
            Width: =660
            X: =700
            Y: =586
```

### Screen14 : DataTable et ModernDataGrid

```yaml
Screens:
  Screen14:
    Properties:
      Fill: =RGBA(234, 234, 234, 1)
      LoadingSpinnerColor: =RGBA(164, 38, 44, 1)
    Children:
      - dtA:
          Control: DataTable@1.0.3
          Properties:
            Height: =300
            Items: |-
              =ForAll(Sequence(30), {n: Value, t: "Ligne " & Value, d: Date(2026, 1, Value)})
            Width: =600
            X: =10
            Y: =10
          Children:
            - dtCn:
                Control: DataTableColumn@1.0.1
                Variant: Number
                Properties:
                  FieldDisplayName: ="N"
                  FieldName: ="n"
                  Text: =ThisItem.n
            - dtCt:
                Control: DataTableColumn@1.0.1
                Variant: Textual
                Properties:
                  FieldDisplayName: ="Texte"
                  FieldName: ="t"
                  Text: =ThisItem.t
            - dtCd:
                Control: DataTableColumn@1.0.1
                Variant: DateTime
                Properties:
                  FieldDisplayName: ="Date"
                  FieldName: ="d"
                  Text: =ThisItem.d
      - mdg:
          Control: ModernDataGrid@1.8.0
          Properties:
            Height: =300
            Items: |-
              =ForAll(Sequence(30), {n: Value, t: "Ligne " & Value, d: Date(2026, 1, Value)})
            OnChange: =Set(nMdg, nMdg + 1)
            Width: =700
            X: =640
            Y: =10
          Children:
            - mdgCn:
                Control: ModernDataGridColumn@1.2.0
                Variant: Number
                Properties:
                  FieldDisplayName: ="N"
                  FieldName: ="n"
                  FieldVariantName: ="%DATACARD_FIELD_VARIANT_NAME.ID%"
                  Value: =%QUALIFIED_DATACARD_FIELD_VALUE.ID%
            - mdgCt:
                Control: ModernDataGridColumn@1.2.0
                Variant: Textual
                Properties:
                  FieldDisplayName: ="Texte"
                  FieldName: ="t"
                  FieldVariantName: ="%DATACARD_FIELD_VARIANT_NAME.ID%"
                  Text: =%QUALIFIED_DATACARD_FIELD_VALUE.ID%
            - mdgCd:
                Control: ModernDataGridColumn@1.2.0
                Variant: DateTime
                Properties:
                  FieldDisplayName: ="Date"
                  FieldName: ="d"
                  FieldVariantName: ="%DATACARD_FIELD_VARIANT_NAME.ID%"
                  Text: =Text(%QUALIFIED_DATACARD_FIELD_VALUE.ID%,%DateTimeFormat.RESERVED%.LongDateTime)
      - ld0:
          Control: Label@2.5.1
          Properties:
            Height: =26
            Size: =8
            Text: ="DT sel=" & dtA.Selected.n & " hf=" & JSON(dtA.HeadingFill) & " hc=" & JSON(dtA.HeadingColor) & " hs=" & dtA.HeadingSize & " hfw=" & Text(dtA.HeadingFontWeight) & " sf=" & JSON(dtA.SelectedFill) & " sc=" & JSON(dtA.SelectedColor) & " hov=" & JSON(dtA.HoverFill) & " fill=" & JSON(dtA.Fill) & " c=" & JSON(dtA.Color) & " sz=" & dtA.Size & " nd=" & dtA.NoDataText
            Width: =1300
            X: =10
            Y: =600
      - ld1:
          Control: Label@2.5.1
          Properties:
            Height: =26
            Size: =8
            Text: |-
              ="DT cols n: w=" & dtCn.Width & " aw=" & dtCn.AutoWidth & " ord=" & dtCn.Order & " | t: w=" & dtCt.Width & " aw=" & dtCt.AutoWidth & " ord=" & dtCt.Order & " | d: w=" & dtCd.Width & " aw=" & dtCd.AutoWidth & " ord=" & dtCd.Order
            Width: =1300
            X: =10
            Y: =626
      - ld2:
          Control: Label@2.5.1
          Properties:
            Height: =26
            Size: =8
            Text: ="MDG sel=" & mdg.Selected.n & " nsel=" & CountRows(mdg.SelectedItems) & " search=" & mdg.SearchText & " n=" & nMdg & " sz=" & mdg.Size & " c=" & JSON(mdg.Color) & " | cols w=" & mdgCn.Width & "/" & mdgCt.Width & "/" & mdgCd.Width
            Width: =1300
            X: =10
            Y: =652
```


### Screen15 : Lookup, Attachments, AddMedia

```yaml
- lkp:
    Control: Lookup
    Properties:
      DataSource: =Contacts
      DisplayFields: =1
      X: =20
      Y: =20
- att:
    Control: Attachments
    Properties:
      X: =20
      Y: =120
      Height: =200
- am:
    Control: AddMedia
    Properties:
      X: =640
      Y: =20
      Height: =200
- lblAt:
    Control: Label
    Properties:
      Text: |-
        ="AT h=" & att.Height & " w=" & att.Width & " max=" & att.MaxAttachments & " n=" & CountRows(att.Attachments) & " add=" & att.AddAttachmentText & " none=" & att.NoAttachmentsText & " maxtxt=" & att.MaxAttachmentsText
      X: =20
      Y: =380
      Width: =1200
- lblAm:
    Control: Label
    Properties:
      Text: |-
        ="AM h=" & am.Height & " w=" & am.Width & " txt=" & am.Text & " fn=" & am.FileName & " media=" & Text(am.Media) & " err=" & am.Error & " chg=" & am.ChangePictureText
      X: =20
      Y: =420
      Width: =1200
- lkA:
    Control: Label
    Properties:
      Text: |-
        ="LKa h=" & lkp.Height & " w=" & lkp.Width & " valid=" & lkp.Valid & " dm=" & lkp.DisplayMode
      X: =20
      Y: =460
      Width: =1200
- lkB:
    Control: Label
    Properties:
      Text: |-
        ="LKb n=" & CountRows(lkp.Items)
      X: =20
      Y: =500
      Width: =1200
```

### Screen17 : Pagination Dataverse d'une galerie

```yaml
- galP:
    Control: Gallery@2.15.0
    Variant: Vertical
    Properties:
      Height: =400
      Items: =Filter('Tâches pp', StartsWith(Titre, "RS-pg"))
      Width: =300
      X: =10
      Y: =10
    Children:
      - lblP:
          Control: Label@2.5.1
          Properties:
            Height: =30
            Text: =ThisItem.Titre
            Width: =200
- bMk:
    Control: Classic/Button
    Properties:
      OnSelect: |-
        =ForAll(Sequence(250), Patch('Tâches pp', Defaults('Tâches pp'), {Titre: "RS-pg" & Text(Value, "000")}))
      Text: ="Creer 250"
      X: =400
      Y: =10
- bRd:
    Control: Classic/Button
    Properties:
      OnSelect: |-
        =Copy(JSON({c: galP.AllItemsCount, n: CountRows(galP.AllItems), vi: galP.VisibleIndex, last: Last(galP.AllItems).Titre}))
      Text: ="Lire"
      X: =400
      Y: =70
- bDel:
    Control: Classic/Button
    Properties:
      OnSelect: |-
        =RemoveIf('Tâches pp', StartsWith(Titre, "RS-pg"));
        Copy("reste=" & CountRows(Filter('Tâches pp', StartsWith(Titre, "RS-pg"))))
      Text: ="Supprimer"
      X: =400
      Y: =130
```

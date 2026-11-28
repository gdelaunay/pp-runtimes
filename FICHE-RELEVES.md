# Fiche de relevé : points en attente des contrôles rendus

## But

Mesurer au player Power Apps, pour chaque point de la liste fermée ci-dessous, **ce que le player affiche ou renvoie**, et rien d'autre. Le rapport servira à une autre session, sans contexte, pour reproduire ces comportements à l'identique.

## Interdits (à relire avant chaque lot)

- Ne relever **aucune** propriété ni aucun comportement hors de la liste du lot. Une remarque hors liste : une ligne dans « Hors périmètre », sans la creuser.
- Ne **rien refaire** de la rubrique « Déjà relevé » d'un lot.
- Ne modifier **aucun fichier** du dépôt `pp-runtimes`. Le seul fichier écrit est le rapport `RELEVES-STUDIO.md` à la racine.
- Ne créer **ni app, ni table, ni connexion**, ni flux. Ne rien écrire dans un autre environnement que celui indiqué.
- Ne **jamais deviner** : une valeur non vue s'écrit « non vu », une action impossible « non obtenu », avec la raison.

## Lieu

- Environnement Dataverse de dev « gd-dev » (sandbox-perso), app canvas **« Relevés »**. Cette app est un bac à sable : on peut y ajouter des écrans, changer ses réglages, la publier. Ne pas créer d'autre app.
- Chrome, piloté par le MCP `chrome-devtools`. Un onglet Studio sur l'app « Relevés » est normalement déjà ouvert ; sinon, l'ouvrir depuis make.powerapps.com (environnement gd-dev, Apps, « Relevés », Modifier).
- Conditions : format tablette 1366 × 768, langue fr-FR, thème par défaut de l'app. Noter en tête du rapport la date et la **version de Studio** : Paramètres (engrenage) → Assistance → « Version de création » (forme `3.xxxxx.xx`).
- **Un écran par lot**, nommé `scrL1`, `scrL2`… (Nouvel écran → Vide, puis renommer). L'écran est gardé à la fin.

## Avancement (session du 28/11/2026)

- Claude in Chrome ne voit pas l'intérieur de l'iframe du player (cross-origin) : il sert à construire les écrans dans Studio ; les relevés restants se font avec chrome-devtools.
- `App.StartScreen` d'origine : `scrModernes`. Actuellement `Switch(Param("s"); "L1"; scrL1; … "L12"; scrL12; scrModernes)`, publié (28/11, 02:33).
- **Tous les écrans sont construits et publiés** : `scrL1` à `scrL12` et `scrL12b` (bouton `btnRetour`, `Back()`), vérifiés dans Studio. Aucun réglage « par le volet » de L4 à L12 n'est fait : il reste à faire pendant le relevé.
- Pour relever un lot : ouvrir le player dans chrome-devtools avec `?s=L…` dans l'URL. Après un réglage par le volet : enregistrer, publier, recharger.
- Passe 1 du volet (publiée le 28/11 vers 14:34) : `attModerne.Items` = `Table({Name:"x.txt"; Value:"https://example.com/x.txt"})`, `DropZoneVisibility.Visible` ; `vidLecteur.ClosedCaptionsUrl` = WebVTT public (`raw.githubusercontent.com/brenopolanski/html5-video-webvtt-example/master/MIB2-subtitles-pt-BR.vtt`, répliques dès 0,5 s), `BorderThickness` 3 ; `audLecteur.Image` `SampleImage`, `ImagePosition.Center` (défaut `Fill`) ; `micEnreg.ImagePosition.Fit` (défaut `Fill`) ; `pdfVue.ShowControls` true. Déjà au défaut : `bcdLegacy.ShowLiveBarcodeDetection` true, `penDessin.Size` 2. Gardés au défaut pour la passe 2 : `camFlux.StreamRate` (500, pour L5.3), `rteTexte.Size` (11, pour L8.1), pins de L9, `linGraph` (L10.2).
- Passe 2 (publiée le 28/11) : les valeurs à tester se choisissent par `&v=…` dans l'URL du player (`?s=L4&v=tile`…). Formules posées :
  - `attModerne` : `DropZoneVisibility` (`hover`, `auto`, `hidden`, sinon `Visible`), `DisplayMode` (`dis`, `view`, sinon `Edit`).
  - `audLecteur.ImagePosition` (`stretch`, `tile`, `fill`, sinon `Center`) ; `vidLecteur.DisplayMode` (`dis`, `view`).
  - `micEnreg.ImagePosition` (`center`, `tile`, sinon `Fit`), `micEnreg.Reset: =rMic`, clic sur `lblCam` = `Set(rMic; true);; Set(rMic; false)` ; `camFlux.StreamRate` (`50`, `0`, sinon 500) ; `lblCam` affiche aussi `First(camFlux.AvailableDevices).Name` et `.Id`.
  - `penDessin.Size` (`10`, sinon 2), `penDessin.Input` (`in1`, `in2`, `in4`, sinon 7).
  - `pdfVue` : `Zoom` (`zboth`, `zheight`, `z150`, sinon `FitWidth`), `FindText` (`find` → « magna »), `FindNext: =fN`, `Page: =If(vP3; 3; 1)`, `Password` (`pwdok` → « 123456 »), `Document` (`vDoc404` → `https://example.com/nope.pdf` ; `pwd`/`pwdok` → `Doc1.pdf` en data URI ; sinon `SamplePdf`). Clic sur `lblPdf` = `Set(fN; true);; Set(fN; false);; Set(vP3; Param("v")="p3");; Set(vDoc404; Param("v")="404")`.
  - `rteTexte.Size` (`20`, `8`, sinon 11) ; `linGraph.DisplayMode` (`dis`).
  - `v3dModele` : `Items: =Table({X:0; Y:1; Z:0; Name:"P1"})`, `PinsX/Y/Z: =ThisItem.X/Y/Z`, `Source` (`404` → `https://example.com/nope.glb`), `ObjectWidth/Height/Depth` (`obj` → 2, sinon 0) ; `lblV3d` avec `Selected.Name`.
  - Paramètres → Mises à jour → Expérimental → « Fonction PDF » : **activée** (origine : désactivée, à remettre).
- `lblPen` : la partie `" strokes=" & CountRows(penDessin.Strokes)` était l'erreur (message générique « Il existe une erreur dans cette formule… ») ; retirée. `Strokes` à étudier par IntelliSense (L6.3).
- Erreur restante : `scrL9` : `lblV3d` (sans doute `Selected.Value`) ; le libellé n'apparaît pas au player, à corriger avant L9.5 et L9.7. Le modèle a déjà 4 pins par défaut (`Items` du contrôle à regarder dans Studio).
  - `scrL10` : avertissement sur `pieVide` (`Items` vide, attendu).
  - `scrL12` : aucune ; `PDF(conOmbre)` est acceptée sans réglage expérimental.

## Méthode (une seule, pour tous les lots)

### Poser les contrôles

1. Sélectionner l'écran du lot dans l'arborescence.
2. Mettre le YAML du lot dans le presse-papiers : `evaluate_script` sur la page Studio, `navigator.clipboard.writeText(yaml)` (ou PowerShell `Set-Clipboard`).
3. Clic droit sur le canevas, Échap, clic sur le canevas, attendre 1 s, `Ctrl+V`. Attendre que Studio ait digéré le collage (20 à 60 s quand l'app est grosse) et vérifier par une capture que les contrôles sont là.
4. Une formule qui contient `: ` s'écrit en bloc `|-` puis `=…` à la ligne (sinon erreur PA1001). Un collage refusé : noter le message exact (PA…), corriger seulement la ligne fautive, recoller.
5. Une propriété dont la valeur est demandée « par le volet » se règle dans le volet Propriétés de Studio, pas dans le YAML. Dans la barre de formule (fr-FR), séparateur d'arguments `;` et chaînage `;;` ; ne jamais faire `Ctrl+A` dans un champ de l'onglet Avancé (cela sélectionne tous les contrôles).

### Lire au player

- **Player publié** : Fichier → Enregistrer, puis Publier ; ouvrir le player (`apps.powerapps.com/play/…`) dans un nouvel onglet `chrome-devtools` (`new_page`). Après une publication, recharger ; si la bannière d'ancienne version paraît, « Actualiser ». Pour arriver directement sur l'écran du lot, mettre temporairement `App.StartScreen` sur lui (noter la valeur d'origine, la remettre à la fin).
- **Valeurs d'une sortie** : un `Label` témoin par valeur, déjà prévu dans chaque YAML (`lbl…`, texte `"nom=" & …`). Lire son texte dans le DOM du player. Une valeur illisible laisse son label vide ou affiche une erreur : la noter telle quelle.
- **Rythme d'un événement** : un compteur `Set(nX; nX + 1)` déjà prévu dans le YAML, affiché par un label témoin.
- **Look** : DOM de l'iframe du player. `take_snapshot` voit l'iframe ; `evaluate_script` avec `args: [uid d'un élément de l'iframe]` s'exécute dans la frame (`el.ownerDocument`). L'app est mise à l'échelle par un `transform` : `offsetWidth`, `clientHeight` sont en px d'app, `getBoundingClientRect` en px écran ; rapporter des **px d'app**. Couleurs par `getComputedStyle`.
- **Survol, appui, glissé** : survol par l'outil `hover` (événement souris réel). Un appui maintenu ou un glissé que les outils ne savent pas faire : **le demander à l'utilisateur** (lui dire quoi faire et quand), puis lire le DOM pendant qu'il tient.
- **Fichiers** (dépôt, choix) : l'outil `upload_file` sur l'`input type=file` ; un glisser-déposer de fichier : le demander à l'utilisateur.
- Avant chaque clic, vérifier la cible (`elementFromPoint` ou snapshot) : un label témoin peut chevaucher le contrôle.
- Scripts courts (moins de 20 s) ; un script long perd la session.

## Livrable : `RELEVES-STUDIO.md` (racine du dépôt)

En tête : date, version de Studio, conditions (taille, langue, thème), écrans créés.

Puis une section par lot, avec **un seul tableau** aux colonnes fixées, une ligne par point numéroté du lot (identifiant `L4.3`…), dans l'ordre :

| Id | Point | Action ou formule posée | Valeur exacte observée | Lecture (DOM, label, capture, utilisateur) | Verdict |
|---|---|---|---|---|---|

Verdict : ✅ conforme à l'hypothèse donnée dans la fiche, ❌ contredite, ➕ sans hypothèse ou comportement nouveau, ⛔ non relevé (raison dans la colonne valeur).

Règles de réponse :
- Messages du player et de Studio **cités exactement, en français**, entre « ».
- Valeurs exactes : px d'app, couleurs `rgb(…)`, textes tels qu'affichés, sorties telles que lues.
- Aucun identifiant (tenant, environnement, app, utilisateur, URL avec identifiant) dans le rapport.
- Après chaque lot, une rubrique **« Hors périmètre »** : une ligne par remarque.
- En annexe, le YAML final de chaque écran (clic droit sur l'écran dans l'arborescence → « Afficher le code »).

## État final

- Réglages de l'app remis à leur valeur d'origine (`StartScreen`, options de Paramètres touchées), notés avant le changement.
- App enregistrée et publiée. Écrans `scrL…` gardés.

---

# Partie A : player web (agent seul)

## L1 : contrôles modernes divers

**But** : cinq points précis de contrôles modernes.

**Déjà relevé, ne pas refaire** : `ModernCardGallery` (grille, cartes, sélection, `GroupBy`, en-tête de groupe, état vide) ; état de chargement `IsLoading` : **abandonné**, ne pas le chercher ; `ModernMetricCard` (mise en page, pastille « Plus 18,6; Positif ») ; `ModernAvatarGroup` en pile `Stack` ; `ModernNumberInput` (saisie, boutons, bornes) ; `FluidGrid` avec `AcceptsFocus` faux (ni `tabindex` ni rôle).

```yaml
- galCartes:
    Control: ModernCardGallery@1.1.0
    Properties:
      Items: =Table({Title:"Carte A1",Subtitle:"a",Grp:"G1"},{Title:"Carte A2",Subtitle:"b",Grp:"G1"},{Title:"Carte B1",Subtitle:"c",Grp:"G2"})
      GroupBy: =ThisItem.Grp
      OnSelect: =Set(nCgSelect, nCgSelect + 1)
      OnChange: =Set(nCgChange, nCgChange + 1)
      X: =20
      Y: =20
      Width: =640
      Height: =420
- lblCg:
    Control: Label
    Properties:
      Text: ="select=" & nCgSelect & " change=" & nCgChange & " selected=" & galCartes.Selected.Title
      X: =20
      Y: =450
      Width: =640
- mtrNegatif:
    Control: ModernMetricCard@1.0.0
    Properties:
      TrendType: =MetricCardTrendType.Negative
      TrendValue: =-7.5
      X: =700
      Y: =20
- mtrNeutre:
    Control: ModernMetricCard@1.0.0
    Properties:
      TrendType: =MetricCardTrendType.Neutral
      TrendValue: =0
      X: =1000
      Y: =20
- avgSpread:
    Control: ModernAvatarGroup@1.3.0
    Properties:
      Layout: =AvatarGroupLayout.Spread
      X: =700
      Y: =260
      Width: =500
- nmbPrecision:
    Control: ModernNumberInput@1.1.2
    Properties:
      Default: =3.14159
      X: =700
      Y: =340
- lblNmb:
    Control: Label
    Properties:
      Text: ="value=" & nmbPrecision.Value
      X: =700
      Y: =390
      Width: =400
- fgdFocus:
    Control: FluidGrid
    Properties:
      AcceptsFocus: =true
      X: =700
      Y: =440
      Width: =300
      Height: =150
```

Cas limite : si `FluidGrid` est refusé au collage, l'insérer par Insérer → rechercher « grille fluide » ; introuvable : ⛔ pour L1.6 et L1.7.

**État** : lot terminé (rapport). `Gap` de `avgSpread` vidé.

## L2 : `ModernAttachments` (pièces jointes modernes)

**But** : le comportement du contrôle avec des fichiers.

**Déjà relevé, ne pas refaire** : rendu à vide (carte, zone de dépôt, état vide, pied « 0 pièces jointes », lien « Joindre un fichier »).

```yaml
- attModerne:
    Control: ModernAttachments@1.4.0
    Properties:
      MaxAttachments: =2
      AcceptedFileTypes: =".txt,.png"
      OnAddFile: =Set(nAttAdd, nAttAdd + 1)
      OnRemoveFile: =Set(nAttRemove, nAttRemove + 1)
      OnUndoRemoveFile: =Set(nAttUndo, nAttUndo + 1)
      OnSelect: =Set(nAttSelect, nAttSelect + 1)
      OnError: =Set(nAttError, nAttError + 1)
      X: =20
      Y: =20
      Width: =500
      Height: =500
- lblAttEvents:
    Control: Label
    Properties:
      Text: ="add=" & nAttAdd & " remove=" & nAttRemove & " undo=" & nAttUndo & " select=" & nAttSelect & " error=" & nAttError
      X: =560
      Y: =20
      Width: =780
- lblAttOut:
    Control: Label
    Properties:
      Text: ="count=" & attModerne.AttachmentsCount & " uploading=" & attModerne.IsUploading & " lastError=" & attModerne.LastError
      X: =560
      Y: =70
      Width: =780
- galAtt:
    Control: Gallery
    Variant: Vertical
    Properties:
      Items: =attModerne.Attachments
      X: =560
      Y: =170
      Width: =780
      Height: =300
    Children:
      - lblAttLigne:
          Control: Label
          Properties:
            Text: ="Name=" & ThisItem.Name
            Width: =760
```

Fichiers de test : créés dans `%TEMP%\releves-L2\` : `a.txt` (« a »), `b.png` (PNG 1 × 1), `c.pdf`.

**État** : lot terminé (rapport). Ajout de fichier : par injection JS dans l'`input type=file` caché (`DataTransfer`), `upload_file` ne l'atteint pas.

## L3 : classiques (DatePicker, Slider, Image)

**But** : survol et appui du sélecteur de date, appui du curseur, `EXIFOrientation` de trois formats.

**Déjà relevé, ne pas refaire** : tout le reste de `Classic/DatePicker` (champ, calendrier, formats) ; `Classic/Slider` au repos, au survol et au glissé ; `Image` (positions, mesures, EXIF du PNG et du JPEG).

```yaml
- dteSurvol:
    Control: Classic/DatePicker@2.6.0
    Properties:
      X: =20
      Y: =20
- sldAppui:
    Control: Classic/Slider@2.1.0
    Properties:
      X: =20
      Y: =120
      Width: =400
- imgGif:
    Control: Image
    Properties:
      Image: ="data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7"
      CalculateOriginalDimensions: =true
      X: =500
      Y: =20
      Width: =100
      Height: =100
- imgBmp:
    Control: Image
    Properties:
      Image: ="data:image/bmp;base64,Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABABgAAAAAAAQAAAATCwAAEwsAAAAAAAAAAAAA/wAAAA=="
      CalculateOriginalDimensions: =true
      X: =620
      Y: =20
      Width: =100
      Height: =100
- imgWebp:
    Control: Image
    Properties:
      Image: ="data:image/webp;base64,UklGRiIAAABXRUJQVlA4IBYAAAAwAQCdASoBAAEADsD+JaQAA3AAAAAA"
      CalculateOriginalDimensions: =true
      X: =740
      Y: =20
      Width: =100
      Height: =100
- lblExif:
    Control: Label
    Properties:
      Text: ="gif=" & imgGif.EXIFOrientation & " bmp=" & imgBmp.EXIFOrientation & " webp=" & imgWebp.EXIFOrientation & " / w=" & imgGif.OriginalWidth & "," & imgBmp.OriginalWidth & "," & imgWebp.OriginalWidth
      X: =500
      Y: =140
      Width: =800
```

**État** : lot terminé (rapport).

## L4 : `Audio`, `Video`

**But** : les points du lecteur non encore mesurés, et la **barre de contrôles de `Video`** (quand elle se montre et se cache).

**Déjà relevé, ne pas refaire** : `Media`, `Fill`, `ShowControls` faux, `Time`, `Duration`, `Paused`, `OnStart`, `OnPause`, `OnEnd`, `StartTime` avant lecture, `AutoStart`, lecture bloquée par le navigateur, `Loop`, `Start` passé à vrai en cours de session.

```yaml
- vidLecteur:
    Control: Video@2.4.2
    Properties:
      OnStart: =Set(nVidStart, nVidStart + 1)
      X: =20
      Y: =20
      Width: =640
      Height: =360
- audLecteur:
    Control: Audio@2.3.1
    Properties:
      X: =20
      Y: =420
      Width: =640
      Height: =120
- vidDemarre:
    Control: Video@2.4.2
    Properties:
      Start: =true
      StartTime: =5
      OnStart: =Set(nVidStart2, nVidStart2 + 1)
      X: =700
      Y: =20
      Width: =640
      Height: =360
- lblVid:
    Control: Label
    Properties:
      Text: ="start=" & nVidStart & " start2=" & nVidStart2 & " t2=" & vidDemarre.Time & " paused2=" & vidDemarre.Paused
      X: =700
      Y: =420
      Width: =640
```

**État** : lot terminé (rapport).

## L5 : capture (Microphone, Camera, Barcode legacy)

**But** : trois points de `Microphone`, le flux continu et la liste des caméras de `Camera`, deux points de `Barcode`.

**Déjà relevé, ne pas refaire** : rendu et enregistrement de `Microphone` ; bouton, flux et photo de `Camera` ; flux, voile et message de `Barcode` en Disabled et View.

Prérequis : le navigateur doit avoir une caméra et un micro ; sinon ⛔ pour les points qui en dépendent. À la demande d'autorisation du navigateur : demander à l'utilisateur de l'accorder (L5.6 : de la refuser).

```yaml
- micEnreg:
    Control: Microphone@2.2.0
    Properties:
      Image: =SampleImage
      X: =20
      Y: =20
      Width: =200
      Height: =200
- camFlux:
    Control: Camera@2.4.0
    Properties:
      StreamRate: =500
      OnStream: =Set(nCamStream, nCamStream + 1)
      X: =260
      Y: =20
      Width: =320
      Height: =240
- lblCam:
    Control: Label
    Properties:
      Text: ="onStream=" & nCamStream & " streamLen=" & Len(camFlux.Stream) & " début=" & Left(camFlux.Stream, 30) & " devices=" & CountRows(camFlux.AvailableDevices)
      X: =260
      Y: =280
      Width: =1000
- bcdLegacy:
    Control: Barcode
    Properties:
      X: =620
      Y: =20
      Width: =320
      Height: =240
```

**État** : lot terminé (rapport).

## L6 : `PenInput`

**But** : les points du stylo non encore mesurés.

**Déjà relevé, ne pas refaire** : cadre, barre et ses boutons, trait, `Image` après un trait, Disabled, View.

```yaml
- penDessin:
    Control: PenInput@2.3.0
    Properties:
      OnSelect: =Set(nPenSelect, nPenSelect + 1)
      Reset: =rPen
      X: =20
      Y: =20
      Width: =640
      Height: =400
- btnPenReset:
    Control: Classic/Button
    Properties:
      Text: ="Reset"
      OnSelect: =Set(rPen, true); Set(rPen, false)
      X: =700
      Y: =20
- lblPen:
    Control: Label
    Properties:
      Text: ="select=" & nPenSelect & " imageLen=" & Len(penDessin.Image) & " imageDébut=" & Left(penDessin.Image, 30) & " strokes=" & CountRows(penDessin.Strokes) & " texte=" & penDessin.RecognizedText
      X: =700
      Y: =80
      Width: =640
```

**État** : lot terminé (rapport).

## L7 : `PDFViewer` et `NativePdfViewer` (web)

**But** : barre et propriétés de navigation de `PDFViewer` ; Disabled de `NativePdfViewer`.

**Déjà relevé, ne pas refaire** : cadre, pages, zoom à la largeur, `Document` URL ou data URI, calque d'échec, `PageCount`, Disabled et View de `PDFViewer` ; bouton de `NativePdfViewer` en Edit.

```yaml
- pdfVue:
    Control: PDFViewer@2.5.0
    Properties:
      OnStateChange: =Set(nPdfState, nPdfState + 1)
      X: =20
      Y: =20
      Width: =640
      Height: =600
- lblPdf:
    Control: Label
    Properties:
      Text: ="state=" & nPdfState & " page=" & pdfVue.CurrentPage & " count=" & pdfVue.PageCount & " zoom=" & pdfVue.ActualZoom & " find=" & pdfVue.CurrentFindText & " pwd=" & pdfVue.PasswordState
      X: =700
      Y: =20
      Width: =640
- pdfVide:
    Control: PDFViewer@2.5.0
    Properties:
      Document: =Blank()
      X: =700
      Y: =80
      Width: =300
      Height: =300
- npdBouton:
    Control: NativePdfViewer@1.0.0
    Properties:
      DisplayMode: =DisplayMode.Disabled
      X: =1040
      Y: =80
```

**État** : lot terminé (rapport).

## L8 : `RichTextEditor`

**But** : les points de l'éditeur de texte enrichi non encore mesurés.

**Déjà relevé, ne pas refaire** : cadre, barre et ses boutons, zone d'édition au défaut, `HtmlText` d'un texte en gras, Disabled et View.

```yaml
- rteTexte:
    Control: RichTextEditor@2.7.1
    Properties:
      OnChange: =Set(nRteChange, nRteChange + 1)
      X: =20
      Y: =20
      Width: =640
      Height: =400
- lblRte:
    Control: Label
    Properties:
      Text: ="change=" & nRteChange & " html=" & rteTexte.HtmlText
      X: =700
      Y: =20
      Width: =640
      Height: =400
```

**État** : lot terminé (rapport).

## L9 : `ViewIn3D`

**But** : les points du visualiseur 3D non encore mesurés.

**Déjà relevé, ne pas refaire** : canvas, nom accessible, fond, caméra orbitale, boutons clavier (présence), bouton Réinitialiser, Disabled et View.

```yaml
- v3dModele:
    Control: ViewIn3D@1.2.23
    Properties:
      OnModelLoad: =Set(nV3dLoad, nV3dLoad + 1)
      OnChange: =Set(nV3dChange, nV3dChange + 1)
      OnSelect: =Set(nV3dSelect, nV3dSelect + 1)
      X: =20
      Y: =20
      Width: =640
      Height: =480
- lblV3d:
    Control: Label
    Properties:
      Text: ="load=" & nV3dLoad & " change=" & nV3dChange & " select=" & nV3dSelect & " selected=" & v3dModele.Selected.Value
      X: =700
      Y: =20
      Width: =640
```

**État** : lot terminé (rapport).

## L10 : graphiques (`BarChart`, `LineChart`, `PieChart`, `Legend`)

**But** : focus clavier, `Disabled`, `Items` vide, police des étiquettes, couleurs désactivées de `Legend`.

**Déjà relevé, ne pas refaire** : géométrie, axes, couleurs, survol, sélection au clic, info-bulles, `Legend` au repos.

```yaml
- barGraph:
    Control: BarChart@2.4.0
    Properties:
      X: =20
      Y: =20
      Width: =400
      Height: =300
- linGraph:
    Control: LineChart@2.3.0
    Properties:
      X: =440
      Y: =20
      Width: =400
      Height: =300
- pieVide:
    Control: PieChart@2.3.0
    Properties:
      Items: =Filter(PieChartSample, false)
      X: =860
      Y: =20
      Width: =300
      Height: =300
- lgdDesactive:
    Control: Legend@2.1.0
    Properties:
      DisplayMode: =DisplayMode.Disabled
      X: =20
      Y: =360
      Width: =400
```

**État** : lot terminé (rapport).

## L11 : réalité mixte, adresse du lien

**But** : l'adresse du lien « Cliquez ici » du bandeau des contrôles de réalité mixte.

**Déjà relevé, ne pas refaire** : bouton, bandeau jaune et son texte.

```yaml
- mrVoir:
    Control: ViewInMR@1.0.34
    Properties:
      X: =20
      Y: =20
```

**État** : lot terminé (rapport).

## L12 : app (transitions, ombre, fonction `PDF`)

**But** : transitions d'écran au retour, ombre `Semilight`, sortie de la fonction `PDF`.

**Déjà relevé, ne pas refaire** : transitions à l'aller ; ombres des autres niveaux.

```yaml
- btnCover:
    Control: Classic/Button
    Properties:
      Text: ="Cover"
      OnSelect: =Navigate(scrL12b, ScreenTransition.Cover)
      X: =20
      Y: =20
- btnUnCover:
    Control: Classic/Button
    Properties:
      Text: ="UnCover"
      OnSelect: =Navigate(scrL12b, ScreenTransition.UnCover)
      X: =20
      Y: =80
- conOmbre:
    Control: GroupContainer@1.5.0
    Variant: ManualLayout
    Properties:
      DropShadow: =DropShadow.Semilight
      Fill: =RGBA(255, 255, 255, 1)
      X: =300
      Y: =20
      Width: =300
      Height: =200
- btnPdf:
    Control: Classic/Button
    Properties:
      Text: ="PDF"
      OnSelect: =Set(vPdf, PDF(conOmbre))
      X: =20
      Y: =140
- lblPdfFn:
    Control: Label
    Properties:
      Text: ="pdf=" & Left(vPdf, 40)
      X: =20
      Y: =200
      Width: =600
```

Préparer un second écran vide `scrL12b` avec un bouton `Back()` (texte « Retour »).

**État** : lot terminé (rapport). Option « Fonction PDF » activée : **à remettre désactivée** à la fin.

---

# Partie B : app mobile Power Apps (avec l'utilisateur et son téléphone)

Ces points ne se voient que dans l'app mobile Power Apps (le player web ne les fait pas). L'agent prépare l'écran, publie, puis **guide l'utilisateur** pas à pas et note ce qu'il rapporte (captures du téléphone bienvenues). Mêmes règles de livrable.

## M1 : `Export` (format de `Data.zip`) — prioritaire

**But** : le contenu exact du fichier écrit par `Export`, pour le lire et l'écrire à l'identique.

```yaml
- btnExport:
    Control: Export
    Properties:
      Data: =Table({Nom:"Alpha", N:1, D:Date(2026,11,1), B:true}, {Nom:"Béta « 2 »", N:2.5, D:Blank(), B:false})
      X: =20
      Y: =20
- impLire:
    Control: Import
    Properties:
      X: =20
      Y: =100
- lblImport:
    Control: Label
    Properties:
      Text: ="lignes=" & CountRows(impLire.Data) & " premier=" & First(impLire.Data).Nom
      X: =20
      Y: =180
      Width: =600
```

Points :
1. **M1.1** Sur le téléphone, toucher `btnExport` : fenêtre proposée (textes exacts), nom du fichier proposé.
2. **M1.2** Récupérer le fichier sur l'ordinateur (l'utilisateur l'envoie ou le dépose dans le dossier temporaire). Lister le contenu de l'archive (noms, tailles) et donner le **contenu brut** de chaque entrée (texte ou hexadécimal des 200 premiers octets si binaire). Ne rien interpréter.
3. **M1.3** Ré-importer ce fichier par `impLire` sur le téléphone : `lblImport`.
4. **M1.4** Export d'une table avec une image (`Data: =Table({Nom:"img", Photo: SampleImage})` par le volet) : contenu de l'archive (l'image est-elle une entrée à part ?).

## M2 : `NativePenInput`

**Déjà relevé** : bouton au player web. À relever : écran de capture (disposition, boutons et leurs textes exacts), `Status` et `ErrorCode` avant capture, après validation, après annulation ; fond (`BackgroundColor`) présent ou non dans le PNG de `Result` (ouvrir le data URI sur l'ordinateur).

## M3 : `NativePdfViewer`

**Déjà relevé** : bouton au player web. À relever : visionneuse (barre, boutons, textes exacts), `Status`, `ErrorCode`, `LastAction` avant ouverture, après fermeture, avec `PdfUrl` vide, avec une URL de document illisible ; `PageCount`.

## M4 : `Geolocation`

**Déjà relevé** : rendu et échec au player web. À relever : textes et couleurs des pastilles au suivi arrêté, en cours, refusé (autorisation de position refusée par l'utilisateur) ; `trackingStatus` et `errorCode` dans chaque état ; état affiché pendant la première demande.

---

# Hors de cette fiche

- **`ModernCardGallery`, état de chargement** : jamais obtenu malgré plusieurs méthodes (filtre, `Refresh`, galerie masquée, réseau lent). Ne pas le chercher sans nouvelle piste.
- **Pages d'une galerie sur SQL Server et Excel** : demandent une connexion que cette fiche interdit de créer. À décider avec l'utilisateur.

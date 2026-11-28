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

Points :
1. **L1.1** `galCartes` : cliquer l'en-tête du groupe « G1 » pour le replier. Chevron replié et déplié : nom de l'icône (classe ou `data-icon-name`), orientation (sens de la pointe), rotation CSS éventuelle.
2. **L1.2** `galCartes` : cliquer une carte. Valeurs de `lblCg` après 1 clic, puis après un 2ᵉ clic sur la même carte, puis après un clic sur une autre carte. Hypothèse : `OnSelect` à chaque clic, `OnChange` seulement quand la sélection change.
3. **L1.3** `mtrNegatif` : texte de la pastille et son nom accessible (`aria-label` ou texte lu par le snapshot). Hypothèse : « Moins 7,5; Négatif ».
4. **L1.4** `mtrNeutre` : même lecture qu'en L1.3.
5. **L1.5** `avgSpread` : taille des cases, pas entre avatars (écart entre les bords gauches), recouvrement éventuel, effet de `Gap` (le passer à 20 par le volet, relire), apparence du « +N ».
6. **L1.6** `nmbPrecision` : régler `Precision` par le volet sur « 0 », puis « 2 », puis « Auto ». Pour chacune : texte affiché dans le champ au chargement, `lblNmb`, puis texte affiché après avoir tapé `2,71828` et quitté le champ (Tab).
7. **L1.7** `fgdFocus` : `tabindex`, `role`, nom accessible ; tabuler jusqu'à lui depuis le contrôle précédent : reçoit-il le focus, quel cadre (épaisseur, couleur, débordement) ?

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

Fichiers de test : créer dans le dossier temporaire de l'OS (pas dans le dépôt) `a.txt` (« a »), `b.png` (une image PNG quelconque), `c.pdf` (un PDF quelconque).

Points :
1. **L2.1** Choisir `a.txt` par le lien « Joindre un fichier » (`upload_file`). Rendu de la pièce dans la liste : hauteur de ligne, icône, nom, taille affichée (texte exact), bouton de suppression (nom accessible), pied. `lblAttEvents`, `lblAttOut`.
2. **L2.2** Ajouter `b.png`. Mêmes lectures. Le pied (texte exact au pluriel).
3. **L2.3** Tenter d'ajouter `c.pdf` (type refusé) : message exact, emplacement, durée d'affichage, `LastError`, compteur `error`.
4. **L2.4** Avec 2 pièces (le maximum), tenter un 3ᵉ fichier : message exact (`MaxAttachmentsText`), état de la zone de dépôt et du lien.
5. **L2.5** Forme des enregistrements : dans Studio, taper dans la barre de formule d'un label `First(attModerne.Attachments).` et noter les colonnes qu'IntelliSense propose, avec leur type ; même chose pour `attModerne.LastAddedFile.`. Au player, lire la valeur de chaque colonne pour `b.png` (un label par colonne ; une colonne binaire : ses 40 premiers caractères).
6. **L2.6** Supprimer `a.txt` : rendu après suppression (bouton « annuler » ? texte exact), compteurs, `LastRemovedFile.Name`. Puis annuler la suppression si le player le propose : compteurs.
7. **L2.7** Cliquer une pièce : effet (ouverture, sélection), compteur `select`, `LastSelectedFile.Name`.
8. **L2.8** Mettre `Items` par le volet à `=Table({Name:"x.txt", Value:"https://example.com/x.txt"})` (si refusé : message exact et ⛔) : rendu de la pièce venue d'`Items`.
9. **L2.9** `DropZoneVisibility` : cette propriété existe-t-elle dans le volet (onglet Avancé) ? Valeurs proposées et défaut ; effet de chacune sur la zone de dépôt.
10. **L2.10** `DisplayMode` par le volet à `DisplayMode.Disabled`, puis `DisplayMode.View` : rendu de la zone, du lien, des pièces, des boutons de suppression ; peut-on ajouter ou supprimer ?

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

Points :
1. **L3.1** `dteSurvol` au survol (outil `hover`) : fond, bordure (couleur et épaisseur), couleur du texte, de l'icône et de son fond ; même chose au survol de l'icône seule.
2. **L3.2** `dteSurvol` appuyé (demander à l'utilisateur de maintenir le clic sur le champ) : mêmes lectures.
3. **L3.3** `sldAppui` appuyé sur la poignée sans bouger (demander à l'utilisateur) : taille de la poignée, couleurs du rail rempli, du rail vide, de la poignée et de sa bordure, bulle de valeur.
4. **L3.4** `lblExif` : les trois `EXIFOrientation` et largeurs d'origine. Hypothèse : 1, 1, 1 et 1, 1, 1. Une image qui ne s'affiche pas : la noter (la valeur lue reste à rapporter).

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

Points :
1. **L4.1** Barre de `vidLecteur` (`ShowControls` vrai) **au repos, avant lecture** : visible ou non ; si visible, ses éléments de gauche à droite (rôle, nom accessible, taille), hauteur et fond de la barre.
2. **L4.2** Même lecture **au survol** de la vidéo avant lecture, puis **pendant la lecture** souris dessus, puis **pendant la lecture souris sortie** : la barre se cache-t-elle, au bout de combien de temps (mesurer par lectures répétées), par fondu ou d'un coup ? Et souris immobile sur la vidéo pendant la lecture ?
3. **L4.3** Volume de `vidLecteur` : cliquer le bouton volume : muet ou curseur ? Rendu (taille, orientation, valeur initiale), rendu du bouton en muet.
4. **L4.4** Plein écran de `vidLecteur` : rendu du bouton, effet du clic (élément passé en plein écran : la vidéo seule ou le contrôle), rendu du bouton pendant le plein écran, sortie.
5. **L4.5** Sous-titres : mettre `ClosedCaptionsUrl` par le volet sur l'URL publique d'un fichier WebVTT de test joignable (en trouver une ; aucune joignable : ⛔). Bouton de sous-titres présent ? Activés au départ ? Rendu du texte (police, taille, fond, position).
6. **L4.6** `Image` et `ImagePosition` de `audLecteur` : mettre `Image` par le volet sur `SampleImage`, puis `ImagePosition` sur `Center`, `Stretch`, `Tile` : rendu de l'image dans le lecteur pour chacune (`background-size`, `background-repeat`, `object-fit` ou dimensions mesurées).
7. **L4.7** `vidDemarre` (`Start` vrai dès le chargement, `StartTime` 5) : au chargement du player sans aucun clic sur la page, la lecture part-elle ? `lblVid` à 1 s et à 3 s.
8. **L4.8** `vidDemarre` lu jusqu'à la fin, puis relancé par son bouton Lire : repart-il de 0 ou de `StartTime` (5) ? `lblVid`.
9. **L4.9** `DisplayMode` de `vidLecteur` par le volet à `Disabled`, puis `View` : rendu de la barre et des boutons, peut-on lancer la lecture ?
10. **L4.10** Bordure et focus de `vidLecteur` : `BorderThickness` 3 par le volet : bordure dessinée où (dedans, débordement) ; tabuler jusqu'au contrôle : quel élément reçoit le focus, cadre `FocusedBorderThickness` (épaisseur, couleur, débordement).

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

Points :
1. **L5.1** `micEnreg` avec `Image` : où l'image est dessinée (fond du bouton ? derrière l'icône ?), puis `ImagePosition` par le volet sur `Fit`, `Center`, `Tile` : rendu de chacune.
2. **L5.2** `Reset` de `micEnreg` : enregistrer 2 s, puis mettre `Reset` à vrai (bouton `Set(rMic; true);; Set(rMic; false)` posé par le volet, `Reset: =rMic`) : `Audio` est-il vidé, le libellé revient-il à « Démarrer » ?
3. **L5.3** `camFlux` : `lblCam` toutes les secondes pendant 5 s. Rythme d'`OnStream` (par seconde), type de `Stream` (début du texte : `data:image/…` ou `blob:` ou autre), longueur.
4. **L5.4** `StreamRate` par le volet à 50, puis à 0 : rythme d'`OnStream` (hypothèse : 100 ms au plus vite ; 0 : pas de flux).
5. **L5.5** `AvailableDevices` : nombre de lignes, puis les colonnes, lues une par une par le volet sur un label (`First(camFlux.AvailableDevices).Name`, `.Id`, `.Value`… ; noter le message exact de Studio pour une colonne qui n'existe pas). Proposer d'abord les noms qu'IntelliSense offre après `First(camFlux.AvailableDevices).`.
6. **L5.6** `bcdLegacy` avec l'autorisation caméra **refusée** (demander à l'utilisateur de la refuser, ou bloquer la caméra dans les réglages du site) : rendu en Edit (texte exact, fond).
7. **L5.7** `bcdLegacy` avec `ShowLiveBarcodeDetection` vrai et un code-barres montré à la caméra (demander à l'utilisateur, impossible sinon : ⛔) : rectangle dessiné (couleur, épaisseur, durée).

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

Points :
1. **L6.1** Avant tout trait : `lblPen` (forme exacte de `Image` : vide, data URI d'une image vide, autre).
2. **L6.2** Un trait (demander à l'utilisateur de tracer une ligne) : `select` augmente-t-il à l'appui, au relâchement, ou pas ?
3. **L6.3** `Strokes` après 2 traits : nombre de lignes, colonnes (lues une par une par le volet, IntelliSense après `First(penDessin.Strokes).`), valeurs du premier trait.
4. **L6.4** `RecognizedText` après avoir écrit un mot en lettres (utilisateur) : valeur.
5. **L6.5** Gomme : sélectionner la gomme, demander à l'utilisateur d'effacer en travers d'un trait : largeur de la zone effacée (mesurer sur `Image` ou sur le canvas : pixels effacés) pour `Size` 2, puis `Size` 10 par le volet.
6. **L6.6** `btnPenReset` : effet sur le dessin, `Image`, `Strokes`.
7. **L6.7** `Input` (défaut 7) : valeurs proposées par le volet et effet de chacune (souris, stylet, toucher).
8. **L6.8** Icônes de la barre : pour chaque bouton, la source de l'icône (balise `img` et son `src`, ou `svg`, ou police d'icônes et son caractère), sa taille.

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

Points :
1. **L7.1** `lblPdf` au chargement, puis `OnStateChange` : combien de fois au chargement ?
2. **L7.2** `ShowControls` vrai par le volet : la barre (position, hauteur, fond, éléments de gauche à droite avec nom accessible et taille, textes exacts).
3. **L7.3** Défilement à la page 2 à la molette (outil `evaluate_script` : `scrollTop` du conteneur des pages) : `CurrentPage` change-t-il ? À quel seuil (haut de la page 2 au haut de la vue, ou milieu) ?
4. **L7.4** `Page` par le volet à 3 : la vue va-t-elle à la page 3 ? `CurrentPage`, `OnStateChange`.
5. **L7.5** `Zoom` par le volet : valeurs proposées ; pour chacune, `ActualZoom` et largeur d'une page en px d'app. Puis `Zoom` à 150 (nombre) si accepté.
6. **L7.6** `FindText` à « PDF » (ou un mot présent dans l'exemple, à lire d'abord) : surlignage (couleur), `CurrentFindText` ; puis `FindNext` (bouton `Set(fN; true);; Set(fN; false)`, `FindNext: =fN`) : effet.
7. **L7.7** `Password` et `ShowPasswordPrompt` : sans PDF protégé joignable, ⛔ ; sinon, invite (textes exacts), `PasswordState` avant et après un bon mot de passe.
8. **L7.8** `pdfVide` (`Document` blank dès le chargement) : rendu (fond, message éventuel exact).
9. **L7.9** Délai du calque d'échec : `Document` par le volet sur une URL qui répond 404 : temps entre le changement et l'apparition du calque (lectures répétées).
10. **L7.10** `npdBouton` en Disabled : fond, couleur du texte, curseur, `disabled` du bouton. Hypothèse (relevé antérieur jugé suspect) : fond bleu `rgb(0, 120, 212)` inchangé.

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

Points :
1. **L8.1** `HtmlText` au chargement, sans saisie (défaut de `Default`) : valeur exacte (le texte est-il rangé dans un `<p>` ?).
2. **L8.2** Taper un caractère dans la zone : `change` augmente-t-il à la frappe, à la sortie du champ (Tab), ou les deux ?
3. **L8.3** `Size` par le volet à 20 : taille de police calculée de la zone d'édition (px) ; puis 8.
4. **L8.4** Bouton Lien : la boîte qui s'ouvre (titre, champs, onglets, boutons : textes exacts, taille de la boîte).
5. **L8.5** Liste « Format de paragraphe » : entrées proposées (textes exacts) ; liste des tailles de police (barre dépliée) : entrées.
6. **L8.6** `HtmlText` exact après : texte en couleur rouge (palette), texte surligné, taille 24, alignement centré, alignement à droite.
7. **L8.7** Focus : tabuler jusqu'au contrôle : élément focalisé, cadre (couleur, épaisseur).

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

Points :
1. **L9.1** Éclairage : capture du cube au chargement ; couleur du pixel au centre de chaque face visible et des points bleus éventuels (`evaluate_script` : `getContext` n'est pas lisible sur WebGL ; faire une capture zoomée et la décrire). Points bleus : reflets ou objets ?
2. **L9.2** Cadrage initial : part de la largeur du canvas occupée par le cube (mesure sur capture), angle de vue (de face, de biais).
3. **L9.3** Boutons clavier : tabuler jusqu'à chacun, Entrée : effet d'un appui (angle tourné, zoom) mesuré sur capture avant/après.
4. **L9.4** `Source` par le volet sur une URL 404 : message d'échec exact et son rendu.
5. **L9.5** Pins : `Items` par le volet à `=Table({X:0,Y:1,Z:0,Name:"P1"})`, `PinsX: =ThisItem.X`, etc. (noms proposés par IntelliSense). Rendu d'un pin, clic dessus : `Selected`, compteurs.
6. **L9.6** `ObjectWidth`/`ObjectHeight`/`ObjectDepth` à 2 et `Units` : effet visible sur le modèle.
7. **L9.7** `lblV3d` : `OnModelLoad` au chargement (combien de fois) ; `OnChange` en tournant le modèle à la souris (demander à l'utilisateur) ; `OnSelect` à un clic sur le modèle.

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

Points :
1. **L10.1** Tabuler depuis le haut de l'écran : ordre des éléments focalisés dans `barGraph` (barres ? une seule zone ?), anneau de focus (couleur, épaisseur, forme, débordement).
2. **L10.2** Même lecture pour `linGraph` (points ou séries).
3. **L10.3** `DisplayMode` de `linGraph` par le volet à `Disabled` : couleurs des courbes, des étiquettes, clic possible ?
4. **L10.4** `pieVide` (`Items` vide) : rendu (vide, message exact, axes).
5. **L10.5** Police des étiquettes de `barGraph` : `font-family` calculée des étiquettes d'axe (HTML) ; police passée au canvas si les étiquettes sont dessinées (sinon « non vu »).
6. **L10.6** `lgdDesactive` : couleur du texte, des pastilles, fond, bordure. Hypothèse : texte `DisabledColor` `rgb(166, 166, 166)`, fond `DisabledFill`.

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

Points :
1. **L11.1** Cliquer `mrVoir` au player : `href` exact du lien « Cliquez ici » du bandeau (attribut, pas la page ouverte), `target`.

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

Points :
1. **L12.1** `btnCover` puis « Retour » : animation du retour (sens, durée, écran qui bouge) ; lire par captures rapprochées ou par les styles `transform` pendant l'animation. Hypothèse : retour en `UnCoverRight`.
2. **L12.2** `btnUnCover` puis « Retour ». Hypothèse : retour en `CoverRight`.
3. **L12.3** `conOmbre` : `box-shadow` exacte.
4. **L12.4** Fonction `PDF` : si Studio refuse la formule (fonction expérimentale à activer dans Paramètres → Mises à jour → Expérimental), noter le message exact, activer l'option si elle existe (noter son état d'origine), sinon ⛔. Au player : `lblPdfFn` après le clic (forme de la valeur : `data:application/pdf…`, `blob:`, autre).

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

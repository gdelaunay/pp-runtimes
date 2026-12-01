# Relevé Studio — mesures restantes (ViewIn3D, ModernAttachments)

- **Date** : 01/12/2026
- **Environnement** : environnement de dev « Développement » (gd-dev)
- **Studio** : version de création 3.26112.12 (Paramètres → Assistance)
- **App** : `Mesures restantes`, canvas vierge, tablette 1366 × 768, fr-FR. Écrans `mAtt`, `mCube`, `mVide` (trois écrans : la fiche n'en décrit que trois).
- **Lecture** : player publié (`apps.powerapps.com/play`), frame `runtime-app.powerplatform.com` lue par Chrome DevTools (`evaluate_script` dans la frame). Échelle de l'app au player : 0,96999 (largeur écran de l'écran / 1366). Toutes les positions sont données en px **locaux de l'app**, sauf mention contraire.
- **Écart de méthode** :
  - **M1** : le sélecteur de fichier natif ne s'ouvre pas sous CDP. Les fichiers ont été remis à l'`<input type="file">` caché de la carte par `DataTransfer` + événement `change`. Ce sont des `File` de 524 288 octets (`petit.bin`) et 2 097 152 octets (`grand.bin`), même nom et même taille que les fichiers prévus.
  - **M2 à M4** : les épingles et le cube sont dessinés dans un `<canvas>` WebGL de 620 × 465 px (DPR 1), sans nœud DOM. La mesure est faite sur des **captures** du contrôle (620 × 465 px, 1 px de capture = 1 px CSS écran), analysées pixel par pixel. Disque bleu = pixels `≈ rgb(0, 120, 212)`. Cube = pixels gris des arêtes, bouton « Réinitialiser » exclu. Conversion en px locaux : ÷ 0,96999. Positions relatives au coin haut-gauche du canvas.

## M1 — `ModernAttachments`, `MaxAttachmentSize` dépassé

- **À vide** : `lblErr` affiche `msg= | src= | kind= | n=0 | up=false | files=0`. La zone de dépôt affiche « Faites glisser les fichiers ici ou cliquez pour parcourir » / « Max 1 Mo par fichier ».
- **`petit.bin` accepté** : `lblErr` passe à `msg= | src= | kind= | n=1 | up=false | files=1`.
  - Ligne de la pièce : nom `petit` + `.bin`, Segoe UI 14 px, graisse 600, `rgb(36, 36, 36)`, à (44 ; 125,5) dans la carte. En dessous, « 512.0 KB » (12 px, 400, `rgb(36, 36, 36)`) suivi de « - Non enregistré ».
  - Pied : « 1 pièce jointe - 1 non enregistré ».
  - Annonce lecteur d'écran : « petit.bin téléchargé(e) ».
- **`grand.bin` refusé** :
  - `lblErr` passe à `msg=Le fichier dépasse la taille maximale autorisée. | src=grand.bin | kind=11 | n=1 | up=false | files=1`.
  - Une ligne d'erreur est **ajoutée en tête de liste**, au-dessus de `petit.bin` : `role=listitem`, 584 × 52 px, à (8 ; 119) dans la carte, fond `rgb(253, 246, 246)`, sans bordure.
    - Icône d'erreur de 18 px, `rgb(177, 14, 28)`, à gauche.
    - Nom `grand.bin` en Segoe UI 14 px, graisse 600, `rgb(36, 36, 36)`.
    - En dessous, le texte exact « Le fichier dépasse la taille maximale autorisée. » : Segoe UI 12 px, graisse 400, `rgb(97, 97, 97)`, à (44 ; 151).
    - Pas de taille affichée.
    - Bouton croix de 24 × 24 à (560 ; 123), libellé accessible « Ignorer l’erreur pour grand.bin ».
  - La pièce refusée **n'est pas comptée** : `n=1`, `files=1`. Le pied reste « 1 pièce jointe - 1 non enregistré ».
  - Annonce lecteur d'écran (`role=status`, invisible, 1 × 1 px) : « Échec du chargement pour grand.bin : Le fichier dépasse la taille maximale autorisée. »
  - Aucun bandeau hors de la carte.
- **Pas 5** : la ligne refusée n'a pas de « Supprimer », seulement la croix « Ignorer l’erreur pour grand.bin ». Un clic retire la ligne d'erreur ; la carte revient à l'état « petit.bin seul ». `lblErr` **garde** `LastError` : `msg=Le fichier dépasse la taille maximale autorisée. | src=grand.bin | kind=11 | n=1 | up=false | files=1`.
- **Pas 4 (glisser-déposer)** : geste fait à la main par l'utilisateur, avec le vrai fichier `grand.bin` (2 Mio) déposé sur une carte vide, lu sur capture. Le refus est **identique** à celui de l'input :
  - même ligne d'erreur, avec l'icône rouge, « grand.bin » et « Le fichier dépasse la taille maximale autorisée. », et la croix ;
  - pièce non comptée, pied « 0 pièces jointes » ;
  - `lblErr` : `msg=Le fichier dépasse la taille maximale autorisée. | src=grand.bin | kind=11 | n=0 | up=false | files=0` ;
  - aucun bandeau hors de la carte.

## M2 — `ViewIn3D`, caméra initiale et pas des déplacements

- `Items = colEpingles` (épingles en (0,0,0), (1,0,0), (0,1,0), (0,0,1)) : **une seule épingle visible**, celle en (0,0,0). Les trois autres n'apparaissent pas.
- **État initial** (vObj = 0) :
  - épingle (0,0,0) centrée à (320,1 ; 299,5), diamètre 11,3 px (11 px écran) ;
  - cube : boîte (243,3 ; 163,9) – (395,9 ; 327,8), soit 152,6 × 163,9 px ;
  - l'épingle (0,0,0) est au centre de la face basse du cube (milieu horizontal du canvas).
  - L'**angle** d'inclinaison de la caméra n'est pas lisible en degrés sur la capture : **non obtenu**. Seules les grandeurs en px ci-dessus ont été relevées. La face du dessus est visible (vue plongeante, capture `m2-init`).
- **Un clic** par bouton de déplacement, avec « Réinitialiser » entre chaque. Après chaque réinitialisation, l'image est identique à l'état initial (vérifié une fois en pixels).

| Bouton | Épingle (centre) | Δ épingle | Boîte du cube | Taille de boîte |
|---|---|---|---|---|
| (initial) | (320,1 ; 299,5) | — | (243,3 ; 163,9) – (395,9 ; 327,8) | 152,6 × 163,9 |
| vers le haut | (320,1 ; 255,2) | Δy = −44,3 | (243,3 ; 120,6) – (395,9 ; 277,3) | 152,6 × 156,7 |
| vers le bas | (320,1 ; 343,3) | Δy = +43,8 | (243,3 ; 207,2) – (395,9 ; 376,3) | 152,6 × 169,1 |
| vers la gauche | (276,3 ; 299,5) | Δx = −43,8 | (190,7 ; 163,9) – (343,3 ; 327,8) | 152,6 × 163,9 |
| vers la droite | (363,4 ; 299,5) | Δx = +43,3 | (295,9 ; 163,9) – (449,5 ; 327,8) | 153,6 × 163,9 |

- En px écran, le pas vaut 42 à 43 px, soit **≈ 6,8 à 6,9 % de la largeur du canvas** (620 px).
- Haut et bas changent aussi la hauteur apparente du cube : 156,7 et 169,1 px contre 163,9 px au départ.

## M3 — `ViewIn3D`, épingles d'exemple (`Items` vide)

- `Items` vide (défaut) : **quatre** épingles visibles. Le cube est identique à M2 initial : (243,3 ; 163,9) – (395,9 ; 327,8).

| Épingle (haut → bas) | Centre (px locaux) | Diamètre (px écran / locaux) |
|---|---|---|
| 1 — milieu, haut du volume | (320,1 ; 239,7) | 11 / 11,3 |
| 2 — arête verticale avant gauche | (245,9 ; 262,4) | 13 / 13,4 |
| 3 — centre de la face basse | (320,1 ; 299,5) | 11 / 11,3 |
| 4 — milieu de l'arête basse avant | (320,1 ; 328,9) | 13 / 13,4 |

- Les descriptions de position (« arête avant gauche »…) sont **visuelles**, sur la capture `m3-vide`.
- `ShowPins = false` (bascule « Afficher les épingles ») : **aucune épingle** ; le cube ne change pas.

## M4 — `ViewIn3D`, diamètre d'épingle selon `Object*`

`ObjectWidth = ObjectHeight = ObjectDepth = vObj`, `Units` par défaut (`Meters`). « Réinitialiser » est cliqué entre chaque mesure.

| vObj | Diamètre épingle (px écran / locaux) | Boîte du cube |
|---|---|---|
| 2 | 2 / 2,1 (3 pixels bleus) | inchangée : (243,3 ; 163,9) – (395,9 ; 327,8) |
| 0,5 | 11 / 11,3 | inchangée |
| 0 (référence) | 11 / 11,3 | inchangée |

## Tableau

| Id | Point | YAML ou formule posé | Action | Valeur exacte observée | Lecture (DOM, capture, label) | Verdict |
|---|---|---|---|---|---|---|
| M1.1 | `lblErr` à vide | `attMax` `MaxAttachmentSize: =1` | chargement | `msg= \| src= \| kind= \| n=0 \| up=false \| files=0` ; zone « Max 1 Mo par fichier » | label + DOM | ➕ |
| M1.2 | Dépôt de 0,5 Mo | idem | `petit.bin` (524 288 o) par l'input | `n=1`, `files=1` ; ligne « petit.bin », « 512.0 KB - Non enregistré » ; pied « 1 pièce jointe - 1 non enregistré » | label + DOM | ✅ accepté |
| M1.3 | Dépôt de 2 Mo | idem | `grand.bin` (2 097 152 o) par l'input | `LastError` : « Le fichier dépasse la taille maximale autorisée. », `Source` `grand.bin`, `Kind` 11 ; ligne d'erreur en tête (fond `rgb(253,246,246)`, icône `rgb(177,14,28)`, texte 12 px `rgb(97,97,97)`) ; pièce non ajoutée ; pas de bandeau | label + DOM | ➕ |
| M1.4 | Même refus par glisser-déposer | idem | glisser-déposer manuel de `grand.bin` sur carte vide | même ligne d'erreur, même message ; `n=0`, `files=0`, pied « 0 pièces jointes » ; pas de bandeau | capture + label | ✅ même message par les deux chemins |
| M1.5 | Retrait de la pièce refusée | idem | croix « Ignorer l’erreur pour grand.bin » | ligne d'erreur retirée ; `LastError` conservé ; `n=1` | label + DOM | ➕ |
| M2.1 | Caméra au chargement | `v3`, `Items: =colEpingles`, `vObj` 0 | chargement | épingle (0,0,0) en (320,1 ; 299,5), Ø 11,3 ; cube 152,6 × 163,9 en (243,3 ; 163,9) ; angle non obtenu | capture | ➕ |
| M2.2 | Déplacer vers le haut | idem | 1 clic | Δy épingle −44,3 px locaux | capture | ➕ |
| M2.3 | Déplacer vers le bas | idem | Réinitialiser puis 1 clic | Δy +43,8 | capture | ➕ |
| M2.4 | Déplacer vers la gauche | idem | Réinitialiser puis 1 clic | Δx −43,8 | capture | ➕ |
| M2.5 | Déplacer vers la droite | idem | Réinitialiser puis 1 clic | Δx +43,3 | capture | ➕ |
| M3.1 | Épingles d'exemple | `v3Vide`, `Items` vide | chargement | 4 épingles : (320,1 ; 239,7), (245,9 ; 262,4), (320,1 ; 299,5), (320,1 ; 328,9) | capture | ✅ quatre |
| M3.2 | `ShowPins` false | bascule « Afficher les épingles » désactivée | republication | 0 épingle | capture | ✅ |
| M4.1 | `Object*` = 2 | `vObj` 2 | clic « 2 » | Ø 2,1 px ; cube inchangé | capture | ✅ |
| M4.2 | `Object*` = 0,5 | `vObj` 0,5 | clic « 0,5 » | Ø 11,3 px ; cube inchangé | capture | ➕ |
| M4.3 | `Object*` = 0 | `vObj` 0 | clic « 0 » | Ø 11,3 px ; cube inchangé | capture | ➕ (référence) |

## Hors périmètre

- `lblPins` reste vide au player : `textContent` vide malgré `Items` à 4 lignes.
- Trois épingles de `colEpingles`, sur les axes à 1 m, ne sont pas dessinées. Seule (0,0,0) l'est.
- Le player sert l'ancienne version après chaque publication. Il faut 1 à 2 rechargements, puis « Actualiser » sur la bannière « Vous utilisez une ancienne version de cette application. Actualisez pour utiliser la version la plus récente. », précédée de « Une nouvelle version de cette application s’annonce. Nous vous informerons quand elle sera disponible. »
- Après « Ignorer l’erreur », la région `role=status` garde le texte « Échec du chargement pour grand.bin : … ».

## État final

- `App.StartScreen` a été pointé temporairement sur `mCube`, puis sur `mVide`, pour atteindre les écrans au player. Il est **remis vide** (valeur d'origine).
- `v3Vide.ShowPins` est remis à vrai (défaut). `attMax.MaxAttachmentSize` reste à 1. `vObj` vaut 0 au démarrage (`OnStart`).
- L'écran vide `Screen1` créé avec l'app a été supprimé.
- App enregistrée et republiée, écrans du relevé conservés.

## Annexe — YAML de l'app

`App.OnStart` (barre de formule fr) :

```
Set(vObj; 0);; ClearCollect(colEpingles; {Nom: "o"; X: 0; Y: 0; Z: 0}; {Nom: "x"; X: 1; Y: 0; Z: 0}; {Nom: "y"; X: 0; Y: 1; Z: 0}; {Nom: "z"; X: 0; Y: 0; Z: 1})
```

Écrans, collés un par un par clic droit sur un écran de l'arborescence → Coller :

```yaml
Screens:
  mAtt:
    Children:
      - attMax:
          Control: ModernAttachments
          Properties:
            MaxAttachmentSize: =1
            X: =20
            Y: =20
            Width: =600
            Height: =400
      - lblErr:
          Control: Label@2.5.1
          Properties:
            Text: ="msg=" & attMax.LastError.Message & " | src=" & attMax.LastError.Source & " | kind=" & Text(attMax.LastError.Kind) & " | n=" & attMax.AttachmentsCount & " | up=" & Text(attMax.IsUploading) & " | files=" & CountRows(attMax.Attachments)
            X: =20
            Y: =440
            Width: =900
            Height: =80
```

```yaml
Screens:
  mCube:
    Children:
      - v3:
          Control: ViewIn3D
          Properties:
            Items: =colEpingles
            PinsX: =ThisItem.X
            PinsY: =ThisItem.Y
            PinsZ: =ThisItem.Z
            ObjectWidth: =vObj
            ObjectHeight: =vObj
            ObjectDepth: =vObj
            X: =20
            Y: =20
            Width: =640
            Height: =480
      - lblPins:
          Control: Label@2.5.1
          Properties:
            Text: ="sel=" & v3.Selected.Nom & " | n=" & CountRows(v3.SelectedItems) & " | items=" & CountRows(v3.Items)
            X: =20
            Y: =520
            Width: =600
      - bObj0:
          Control: Classic/Button@2.2.0
          Properties:
            Text: ="0"
            OnSelect: =Set(vObj, 0)
            X: =680
            Y: =20
      - bObj05:
          Control: Classic/Button@2.2.0
          Properties:
            Text: ="0,5"
            OnSelect: =Set(vObj, 0.5)
            X: =680
            Y: =80
      - bObj2:
          Control: Classic/Button@2.2.0
          Properties:
            Text: ="2"
            OnSelect: =Set(vObj, 2)
            X: =680
            Y: =140
```

```yaml
Screens:
  mVide:
    Children:
      - v3Vide:
          Control: ViewIn3D
          Properties:
            X: =20
            Y: =20
            Width: =640
            Height: =480
```

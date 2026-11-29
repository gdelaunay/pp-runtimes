# Fiche de relevé — mesures restantes (ViewIn3D, ModernAttachments)

## But

Quatre mesures seulement, celles qui manquent pour finir les contrôles déjà rendus :

1. **M1** — `ModernAttachments` : ce qui se passe quand un fichier dépasse `MaxAttachmentSize` (message exact, ligne d'erreur, sorties).
2. **M2** — `ViewIn3D` : l'inclinaison de la caméra au chargement et le pas des quatre déplacements au clavier (haut, bas, gauche, droite).
3. **M3** — `ViewIn3D` : les positions des quatre épingles d'exemple montrées quand `Items` est vide.
4. **M4** — `ViewIn3D` : le diamètre d'une épingle quand `Object*` change la taille du modèle.

Rien d'autre : ni les propriétés déjà décrites, ni les autres contrôles.

## Interdits

- Ne relever **aucune propriété hors de cette liste**, ne **rien tester hors des actions numérotées**, ne modifier **aucun fichier du dépôt**.
- Ne créer **ni app hors de celle décrite ici, ni table, ni connexion, ni flux**.
- Ne pas deviner : une valeur non lue s'écrit « non vu » ou « non obtenu », jamais une estimation.
- Ne pas conclure ni proposer de code : le rapport ne contient que ce qui a été observé.

## Lieu

- Power Apps Studio, environnement de dev habituel (accès décrit dans les consignes `studio.md`), app canvas **vierge, tablette 1366 × 768, fr-FR**, nommée `Mesures restantes`.
- Quatre écrans, posés par collage du YAML ci-dessous (méthode : Paramètres → Général → Description, copier, clic droit sur le canevas, `Ctrl+V`, 10 contrôles au plus par collage).
- Le player ne joue que la **version publiée** : enregistrer, publier, recharger (voir les consignes `dom.md` pour l'attache de la frame `runtime-app.powerplatform.com`).

## Méthode de lecture (une seule, pour les quatre mesures)

Tout se lit dans le **DOM de la frame du player** avec `browser_execute_js` (voir les consignes `dom.md`) :

- valeurs de formules : **labels témoins** (ils sont dans le YAML), `textContent` ;
- géométrie : `getBoundingClientRect()` de l'élément, en px **écran**, puis report en px **locaux de l'app** en divisant par l'échelle (largeur écran de l'écran / 1366, voir les consignes `dom.md`) ;
- pour le canvas 3D, les épingles : d'abord chercher si elles sont des nœuds du DOM (clic droit → Inspecter sur une épingle) ; si oui, `getBoundingClientRect()` de chacune, centre = `left + width / 2`, `top + height / 2`, **relatif au canvas**. Si ce sont des pixels dessinés dans le canvas, faire une **capture** du contrôle et mesurer sur l'image (centre du disque bleu, diamètre du disque en pixels), en notant l'échelle de la capture.

Une seule méthode par mesure : si le DOM suffit, pas de capture ; si la capture est nécessaire, le dire et donner les pixels lus.

## Liste fermée

### Écran `mAtt` — M1

YAML posé (2 contrôles au plus, un collage) :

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

Actions :

1. Préparer deux fichiers avec l'utilisateur : `petit.bin` de **0,5 Mo** et `grand.bin` de **2 Mo** (l'agent ne crée pas de fichiers).
2. Relever `lblErr` à vide, puis déposer `petit.bin` (glisser-déposer ou « Joindre un fichier ») : relever `lblErr` **et** la carte (ligne de la pièce : texte exact, tailles, couleurs).
3. Déposer `grand.bin` par le même chemin : relever `lblErr`, le DOM de la carte **entier** (texte exact de la ligne d'erreur, sa couleur, sa police et sa taille, sa position dans la carte, la présence ou l'absence de la pièce dans la liste, l'état du pied), et tout bandeau apparu hors de la carte (texte exact).
4. Relever aussi l'échec par **glisser-déposer** si le pas 3 a été fait par le bouton (et inversement) : même lecture, pour dire si les deux chemins donnent le même message.
5. Cliquer « Supprimer » sur la pièce refusée s'il existe, et relever ce qui reste dans la carte et dans `lblErr`.

### Écran `mCube` — M2 et M4

YAML (un collage pour le contrôle, un pour les trois boutons) :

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

Et dans `App.OnStart` : `Set(vObj, 0); ClearCollect(colEpingles, {Nom: "o", X: 0, Y: 0, Z: 0}, {Nom: "x", X: 1, Y: 0, Z: 0}, {Nom: "y", X: 0, Y: 1, Z: 0}, {Nom: "z", X: 0, Y: 0, Z: 1})` — quatre épingles sur les axes du modèle, suffisantes pour retrouver la caméra.

Actions M2 (au clavier uniquement, **pas** de souris sur le canvas) :

1. Charger l'écran, relever les 4 épingles (position px relatif au canvas, et diamètre) **et** le cadre du modèle : le cube est en fil de fer, noter la boîte englobante de ses arêtes en px (capture si le DOM ne la donne pas).
2. Cliquer **une fois** sur « Déplacer le modèle vers le haut », relever les 4 épingles.
3. « Réinitialiser », puis répéter pour « Déplacer le modèle vers le bas », « vers la gauche », « vers la droite » : une mesure par bouton, en réinitialisant à chaque fois.

Actions M4 (dans l'ordre, en réinitialisant entre chaque) :

4. Cliquer « 2 » (`Object*` à 2, `Units` au défaut `Meters`) : relever le diamètre d'une épingle et le cadre du modèle.
5. Cliquer « 0,5 » : même lecture.
6. Cliquer « 0 » (défaut) : même lecture — c'est la valeur de référence.

### Écran `mVide` — M3

YAML (1 contrôle) :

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

Actions :

1. `Items` vide (le défaut) : compter les épingles visibles — elles doivent être **quatre** — et relever la position px de chacune (relatif au canvas) et la boîte englobante du cube.
2. Confirmer en une lecture que `ShowPins` à `false` les retire toutes (le défaut vrai les montre).

## Déjà relevé, à ne pas refaire

- `ViewIn3D` : cadrage à 24,6 % de la largeur du canvas, centré, vue de face légèrement plongeante (visuel) ; fond `rgb(230, 235, 240)` ; bouton « Réinitialiser » 44 px bleu à 15 du coin ; zoom au clavier +6,4 % d'emprise ; rotation au clavier « d'un angle franc » (non chiffré) ; épingles : disque `rgb(0, 120, 212)` à liseré blanc de ≈ 11 px, anneau ≈ 23 px et point blanc une fois sélectionnée, clic → `OnSelect` + `Selected` ; quatre épingles d'exemple quand `Items` est vide, remplacées par celles d'`Items` ; `OnModelLoad` une fois par chargement ; ni la rotation, ni le zoom, ni un clic sur le modèle ne jouent `OnChange` ou `OnSelect` ; `Object*` à 2 garde le cadrage et rend l'épingle minuscule (2–3 px).
- `ModernAttachments` : refus au-delà de `MaxAttachments` (`LastError` : `Message`, `Source`, `Kind` 11, puis `OnError`) ; `AcceptedFileTypes` ne filtre pas ; `DropZoneVisibility`, `Disabled`, `View`, le pied, `OnSelect` sur le nom, `OnAddFile` / `OnRemoveFile` / `OnUndoRemoveFile`.
- Tout le reste du catalogue et des fonctions.

## Cas limites prévus

- Un fichier de 2 Mo est accepté : le noter (« pas de refus à 2 Mo avec `MaxAttachmentSize` 1 »), passer au point suivant.
- L'app refuse le collage (`ModernAttachments` ou `ViewIn3D` absent du volet Insérer) : le noter, passer à la mesure suivante, ne pas chercher de contournement.
- Les épingles ne sont pas dans le DOM (pixels du canvas) : capture obligatoire, le dire, et donner les pixels lus avec l'échelle de la capture.
- Le player sert une version ancienne après publication : recharger, « Actualiser » si la bannière apparaît, et le noter.
- Une épingle posée hors du modèle n'apparaît pas : le noter et garder les positions des autres.

## Livrable

Le rapport `RELEVES-STUDIO.md` à la racine (il remplace celui de la passe précédente, déjà consommé), autonome, en tête : date, environnement, version de Studio (URL de l'iframe, `/v3.xxxxx/`), app et écrans créés, taille et langue. Puis une section par mesure (M1 à M4), et un tableau unique aux colonnes fixées, une ligne par point :

| Id | Point | YAML ou formule posé | Action | Valeur exacte observée | Lecture (DOM, capture, label) | Verdict |
|---|---|---|---|---|---|---|

Plus une rubrique **Hors périmètre**, une ligne par remarque, sans la creuser. YAML complet de l'app en annexe, pour la refaire. Aucun identifiant (tenant, environnement, app, objet).

## État final

Republier l'app avec les écrans du relevé conservés ; remettre `MaxAttachmentSize` et `Object*` aux valeurs des pas de référence et le noter. Rien d'autre n'est changé dans Studio.

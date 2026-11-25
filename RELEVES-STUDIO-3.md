# Relevés Studio — fiche 3 : lecture de `Audio` et `Video` au player

- **Date** : 25/11/2026
- **Studio** : version de création 3.26112.12 (Paramètres → Assistance).
- **Lieu** : app « Relevés » (tablette 1366×768, fr-FR), écran `scrLecture` ; player web publié.
- **Navigateur** : Chrome (profil chrome-devtools), lecture du DOM de l'iframe `runtime-app.powerplatform.com`. Tailles en px d'app (`offsetWidth`/`offsetHeight`).
- **Thème** : thème par défaut de l'app (classique).
- **Méthode** : défauts lus sur un `Audio` et un `Video` posés par le volet Insérer, puis supprimés. Contrôles de relevé collés en YAML (annexe), avec un compteur par événement. Valeurs : boutons `Copy(JSON(…))` lus dans le presse-papiers. Clics sur les boutons du lecteur par CDP (événements trusted). `currentTime`/`paused` natifs lus en JS juste avant chaque copie.
- **Médias** : défauts `SampleAudio` (`…/ctrllib/audioPlayback/media/SampleAudio.mp3`, 12,022813 s) et `SampleVideo` (`…/ctrllib/videoPlayback/media/SampleVideo.mp4`, 13,013 s), servis par `content.powerapps.com`. Les URL samplelib n'ont pas servi.
- **Compteurs** : variables globales jamais initialisées. `null` = jamais incrémenté (Blank).
- **Légende des verdicts** : ✅ vu ; ➕ fait nouveau ; ❌ contredit ; ⛔ non relevé.

## Audio (`Audio@2.3.1`)

Contrôles : `aud1` (défauts, compteurs `nStartA`/`nPauseA`/`nEndA`, `Start: =goA`), `aud2` (`ShowControls: =false`), `aud3` (`AutoStart: =true`), `aud4` (`Loop: =true`), `aud5` (`StartTime: =2`).

| N° | Point | Réglage posé | Valeur lue (JSON exact) | Méthode | Verdict |
|---|---|---|---|---|---|
| 1 | Défaut de `Media` | Insertion par le volet | `SampleAudio` (barre de formule). Le YAML copié ne contient que `BorderColor: =RGBA(0, 18, 107, 1)`, `Fill: =RGBA(56, 96, 178, 1)`, `X`, `Y`. `Image` : « Aucun ». | Barre de formule, « Copier » | ✅ |
| 2a | Rendu par défaut | `aud1` | `<audio class="appmagic-audio-playback-audio" src="…/SampleAudio.mp3">` natif en `display: none` : pas de `controls`, pas d'`autoplay`, pas de `loop`, `preload` = `metadata`, `volume` = 0.5, aucun `<track>`. La barre est dessinée en HTML : `div.appmagic-audio-playback` 485×65, fond `rgb(15, 108, 189)`, texte blanc ; `div.appmagic-audio-playback-controls` en flex. Dans l'ordre : bouton lecture 35×35 (`aria-label`/`title` « Lire  », `border-radius: 50%`, bordure 2px blanche, fond `iconPlay.svg`) ; temps écoulé (12px Segoe UI, blanc, « 00:00:00 », libellé masqué 1×1 « Temps écoulé ») ; barre de progression 229×8 (piste 2px `rgba(255, 255, 255, 0.4)`, remplissage `rgba(255, 255, 255, 0.5)`, pouce `img` 20×20, `input` range 229×20) ; durée (« 00:00:12 », libellé « Heure totale ») ; bouton volume 35×35 (« Activer/désactiver le contrôle du volume ») avec un curseur de volume 65×35 masqué (`visibility: hidden`, `opacity: 0`). Un calque `div.appmagic-audio-playback-disabled-overlay` (`rgba(119, 119, 119, 0.5)`) est en `display: none`. | DOM | ✅ |
| 2b | `ShowControls` = false | `aud2` | `div.appmagic-audio-playback-controls` en `display: none`. Le rectangle 485×65 de fond `rgb(15, 108, 189)` reste affiché, sans bouton. | DOM | ✅ |
| 3 | Avant lecture | `aud1` | `{"Duration":12.022813,"Paused":true,"Time":0,"go":null,"nEnd":null,"nPause":null,"nStart":null}` | Copy | ✅ |
| 4 | Lecture par le bouton, puis 2 s | Clic sur « Lire  » | `{"Duration":12.022813,"Paused":false,"Time":1.135856,"go":null,"nEnd":null,"nPause":null,"nStart":1}`. `currentTime` natif lu avant la copie : 1.239424. `Time` est donc en retard sur la position réelle. | Copy + JS | ➕ |
| 5 | Pause | Clic sur le même bouton | `{"Duration":12.022813,"Paused":true,"Time":10.151055,"go":null,"nEnd":null,"nPause":1,"nStart":1}` | Copy | ✅ |
| 6 | Fin du média | Reprise par le bouton, puis attente de la fin | `{"Duration":12.022813,"Paused":false,"Time":12.022813,"go":null,"nEnd":1,"nPause":1,"nStart":2}`. Natif : `paused` = true, `ended` = true. **`Paused` reste false à la fin** et **`OnPause` n'est pas appelé à la fin**. `OnStart` est appelé à la reprise après une pause (`nStart` passe à 2). Le bouton revient à « Lire  » et les deux temps affichent « 00:00:12 ». | Copy + JS | ➕ |
| 7a | `AutoStart`, page déjà cliquée | `aud3`, écran de démarrage ; player rechargé par un clic sur « Actualiser » | 2,5 s après l'ouverture : `"a3P":false,"a3T":6.401298,"a3s":1,"a3p":null,"a3e":null`. Le média démarre seul et `OnStart` est appelé. L'attribut natif `autoplay` reste false : le démarrage passe par JS. À la fin : `"a3P":false,"a3T":12.022813,"a3e":1,"a3p":null`. | Copy + JS | ✅ |
| 7b | `AutoStart`, aucun clic avant l'ouverture | `aud3`, player ouvert dans un nouvel onglet par simple navigation | Lecture bloquée par le navigateur, **sans aucun message** (console comme interface). Natif : `currentTime` = 0, `paused` = true. Pourtant le bouton affiche « Interrompre  » et `"a3P":false,"a3T":0,"a3s":null,"a3p":null,"a3e":null` : **`Paused` vaut false et `OnStart` n'est pas appelé**. Un clic ailleurs sur la page (bouton `cp2`) ne relance rien : 2 s plus tard, natif `currentTime` = 0, `paused` = true. Un seul clic sur le bouton « Interrompre  » du lecteur lance la lecture : `"a3P":false,"a3T":0.672205,"a3s":1`. | Copy + JS | ➕ |
| 8 | `Loop` = true | `aud4`, lecture par le bouton, deux tours | Après deux fins : `"a4P":false,"a4T":7.941919,"a4s":3,"a4p":null,"a4e":2`. Le média redémarre à 0 ; à chaque tour, `OnEnd` puis `OnStart` sont appelés, jamais `OnPause`. L'attribut natif `loop` reste false. Événements natifs par tour : `pause@12.02`, `ended@12.02`, `play@0.00`, `seeked@0.00`. | Copy + écouteurs JS | ➕ |
| 9 | `StartTime` = 2 | `aud5` | Avant lecture : `"a5T":2,"a5P":true,"a5s":null` (natif `currentTime` = 2, affichage « 00:00:02 »). 0,3 s après le clic sur Lire : natif 2.250633, puis `"a5T":2.202941,"a5P":false,"a5s":1`. | Copy + JS | ✅ |
| 10 | `Start` | `Start: =goA`, boutons `Set(goA, true)` / `Set(goA, false)` (compteurs remis à 0, média à la fin d'un tour précédent) | `go` = true, 2 s plus tard : `{"Duration":12.022813,"Paused":false,"Time":1.675911,"go":true,"nEnd":0,"nPause":0,"nStart":1}`. La lecture démarre et repart de 0 depuis la fin. `go` = false : `{"Duration":12.022813,"Paused":true,"Time":9.847884,"go":false,"nEnd":0,"nPause":1,"nStart":1}`. La lecture s'arrête en pause (pas de retour à 0) et `OnPause` est appelé. | Copy + JS | ✅ |

## Video (`Video@2.4.2`)

Contrôles : `vid1` (défauts, compteurs `nStartV`/`nPauseV`/`nEndV`, `Start: =goV`), `vid2` (`ShowControls: =false`), `vid3` (`AutoStart`), `vid4` (`Loop`), `vid5` (`StartTime: =2`), `vid6` (`Image: =SampleImage`, `ImagePosition` Fill par défaut, `ClosedCaptionsUrl`), `vid7` (`Image: =SampleImage`, `ImagePosition.Fit`). `vid3` à `vid7` mesurent 200×120.

| N° | Point | Réglage posé | Valeur lue (JSON exact) | Méthode | Verdict |
|---|---|---|---|---|---|
| 1 | Défauts de `Media` et `Image` | Insertion par le volet | `Media` = `SampleVideo`. `Image` vide (onglet Avancé ; « Aucun » dans Affichage). `ImagePosition` = `ImagePosition.Fill`. YAML copié : `BorderColor: =RGBA(0, 18, 107, 1)`, `Fill: =RGBA(56, 96, 178, 1)`, `X`, `Y`. Taille 484×272. | Barre de formule, Avancé, « Copier » | ✅ |
| 2a | Rendu par défaut | `vid1` | `<video class="appmagic-video-playback-video" playsinline webkit-playsinline poster="" src="…/SampleVideo.mp4">` natif 484×272 (`object-fit: contain`) : pas de `controls`, pas d'`autoplay`, pas de `loop`, `preload` = `metadata`, `volume` = 0.5. Il contient `<track kind="captions" src="">`. L'attribut `crossorigin` n'est posé (`anonymous`) que si `ClosedCaptionsUrl` est renseigné. Fond du conteneur `div.appmagic-video-playback` : `rgb(15, 108, 189)`. Calque `div.appmagic-video-playback-controls-container.show-overlay` (flex) : bouton `play-pause-container` 484×222 (« Lire  ») portant un pictogramme 100×100 `play.svg` centré ; barre du bas `div.appmagic-video-playback-controls` 484×50, fond `rgba(0, 0, 0, 0.5)`, qui contient la barre de progression 436×8 (mêmes couleurs que l'Audio) puis une ligne 436×42 : « 00:00:00 » / « 00:00:13 » (12px, blanc), et à droite les boutons sous-titres (`display: none` sans URL, « Légendes du bouton bascule »), volume 36×36 (curseur 65×36 masqué) et plein écran 36×36 (« Plein écran »). | DOM | ✅ |
| 2b | `ShowControls` = false | `vid2` | `div.appmagic-video-playback-controls-container` en `display: none`. Seul le `<video>` 484×272 reste. | DOM | ✅ |
| 2c | Calque en lecture | `vid1` en lecture | Le calque perd la classe `show-overlay` et passe à `opacity: 0`. À la fin, il reprend `show-overlay` (`opacity: 1`) et le bouton revient à « Lire  ». Pendant la lecture, le bouton s'appelle « Interrompre  » et porte `pause.svg`. | DOM | ➕ |
| 3 | Avant lecture | `vid1` | `{"Duration":13.013,"Paused":true,"Time":0,"go":null,"nEnd":null,"nPause":null,"nStart":null}` | Copy | ✅ |
| 4 | Lecture par le bouton, puis 2 s | Clic sur « Lire  » (après rechargement, voir Hors périmètre) | `{"Duration":13.013,"Paused":false,"Time":1.803523,"go":null,"nEnd":null,"nPause":null,"nStart":1}`. `currentTime` natif lu avant la copie : 2.09992. `Time` est en retard. | Copy + JS | ➕ |
| 5 | Pause | Clic sur « Interrompre  » | `{"Duration":13.013,"Paused":true,"Time":11.761174,"go":null,"nEnd":null,"nPause":1,"nStart":1}` | Copy | ✅ |
| 6 | Fin du média | Reprise, puis attente de la fin | `{"Duration":13.013,"Paused":false,"Time":13.013,"go":null,"nEnd":1,"nPause":1,"nStart":2}`. Natif : `paused` = true, `ended` = true. Comme pour l'Audio : **`Paused` reste false à la fin**, **`OnPause` n'est pas appelé à la fin**, et `OnStart` est rappelé à la reprise. | Copy + JS | ➕ |
| 7a | `AutoStart`, page déjà cliquée | `vid3`, mêmes conditions que l'Audio | `"v3P":false,"v3T":6.422217,"v3s":1,"v3p":null,"v3e":null`. Le média démarre seul, le son est actif (`muted` = false) et `OnStart` est appelé. `autoplay` natif reste false. À la fin : `"v3P":false,"v3T":13.013,"v3e":1,"v3p":null`. | Copy + JS | ✅ |
| 7b | `AutoStart`, aucun clic avant l'ouverture | `vid3`, nouvel onglet ouvert par navigation | Même blocage silencieux que l'Audio. Natif : `currentTime` = 0, `paused` = true, `muted` = false. Le bouton affiche « Interrompre  » et `"v3P":false,"v3T":0,"v3s":null,"v3p":null,"v3e":null`. Un clic ailleurs sur la page ne relance rien. | Copy + JS | ➕ |
| 8 | `Loop` = true | `vid4`, deux tours | `"v4P":false,"v4T":5.828682,"v4s":3,"v4p":null,"v4e":2`. Mêmes faits que l'Audio : redémarrage à 0, `OnEnd` et `OnStart` à chaque tour, pas d'`OnPause`, `loop` natif false. Événements par tour : `pause@13.01`, `ended@13.01`, `play@0.00`, `seeked@0.00`. | Copy + écouteurs JS | ➕ |
| 9 | `StartTime` = 2 | `vid5` | Avant lecture : `"v5T":2,"v5P":true,"v5s":null`. 0,3 s après Lire : natif 2.249222, puis `"v5T":2.201975,"v5P":false,"v5s":1`. | Copy + JS | ✅ |
| 10 | `Start` | `Start: =goV` (média à la fin d'un tour précédent) | `go` = true, 2 s plus tard : `{"Duration":13.013,"Paused":false,"Time":1.961859,"go":true,"nEnd":0,"nPause":0,"nStart":1}`. La lecture repart de 0. `go` = false : `{"Duration":13.013,"Paused":true,"Time":9.378005,"go":false,"nEnd":0,"nPause":1,"nStart":1}`. Mise en pause (pas de retour à 0) et `OnPause` appelé. | Copy + JS | ✅ |
| 11a | `Image` en affiche, `ImagePosition` = Fill | `vid6` | Deux supports à la fois : l'attribut `poster` du `<video>` vaut l'URL de `SampleImage.svg` (`…/ctrllib/image/images/SampleImage.svg`, `object-fit: contain`), et le conteneur `div.appmagic-video-playback` porte en style inline `background-image` sur cette même image, avec `background-size: cover; background-repeat: no-repeat; background-position: center center;` et `background-color: rgb(15, 108, 189)`. | DOM | ➕ |
| 11b | `ImagePosition` = Fit | `vid7` | Même `poster`. Fond du conteneur avec `background-size: contain` (le reste est identique). Sans `Image` (`vid1`), `background-image: none`, `background-size: cover` et `poster=""`. | DOM | ➕ |
| 11c | `ClosedCaptionsUrl` | `vid6` : `"https://example.com/sous-titres.vtt"` | `<track kind="captions" src="https://example.com/sous-titres.vtt">` est présent, sans `srclang`, `label` ni `default`. `textTracks[0].mode` = `disabled`. `crossorigin="anonymous"` est posé sur le `<video>`. Le bouton sous-titres passe en `display: block`, avec `aria-pressed` = false. Aucune erreur en console (URL factice). | DOM | ✅ |

## Hors périmètre

- Au premier essai du point 4 Video, la lecture s'est arrêtée à 0.015676 s. `vid1.error.message` : `PipelineStatus::PIPELINE_ERROR_READ: FFmpegDemuxer: data source error`. Le player affichait « Interrompre  » alors que `Time` = 0.015676, `Paused` = true, `nPause` = 1, `nStart` = 1. Un nouveau clic n'a pas relancé la lecture. Après rechargement du player, la lecture a marché normalement.
- L'insertion par le volet écrit `Fill: =RGBA(56, 96, 178, 1)` et `BorderColor: =RGBA(0, 18, 107, 1)` dans le YAML. Sans ces propriétés (contrôles collés), le fond rendu est `rgb(15, 108, 189)`.
- Avant le relevé, `App.StartScreen` valait `scrR6`, mais le player ouvrait `scrMedias`. Non creusé.
- Le volume natif est à 0.5 au chargement, pour l'Audio comme pour le Video.

## Annexe : YAML de `scrLecture`

Obtenu par « Copier » sur l'écran dans l'arborescence. `Media` n'apparaît pas parce qu'il vaut le défaut (`SampleAudio` / `SampleVideo`).

```yaml
Screens:
  scrLecture:
    Children:
      - aud1:
          Control: Audio@2.3.1
          Properties:
            OnEnd: =Set(nEndA, nEndA + 1)
            OnPause: =Set(nPauseA, nPauseA + 1)
            OnStart: =Set(nStartA, nStartA + 1)
            Start: =goA
            X: =20
            Y: =20
      - vid1:
          Control: Video@2.4.2
          Properties:
            OnEnd: =Set(nEndV, nEndV + 1)
            OnPause: =Set(nPauseV, nPauseV + 1)
            OnStart: =Set(nStartV, nStartV + 1)
            Start: =goV
            X: =20
            Y: =110
      - bCpA:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({Time: aud1.Time, Duration: aud1.Duration, Paused: aud1.Paused, nStart: nStartA, nPause: nPauseA, nEnd: nEndA, go: goA}))
            Text: ="cpA"
            Width: =120
            X: =700
            Y: =20
      - bGoA:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(goA, true)
            Text: ="goA"
            Width: =120
            X: =830
            Y: =20
      - bStopA:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(goA, false)
            Text: ="stopA"
            Width: =120
            X: =960
            Y: =20
      - bCpV:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({Time: vid1.Time, Duration: vid1.Duration, Paused: vid1.Paused, nStart: nStartV, nPause: nPauseV, nEnd: nEndV, go: goV}))
            Text: ="cpV"
            Width: =120
            X: =700
            Y: =70
      - bGoV:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(goV, true)
            Text: ="goV"
            Width: =120
            X: =830
            Y: =70
      - bStopV:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(goV, false)
            Text: ="stopV"
            Width: =120
            X: =960
            Y: =70
      - bRaz:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: =Set(nStartA, 0); Set(nPauseA, 0); Set(nEndA, 0); Set(nStartV, 0); Set(nPauseV, 0); Set(nEndV, 0)
            Text: ="raz"
            Width: =120
            X: =1090
            Y: =20
      - aud2:
          Control: Audio@2.3.1
          Properties:
            ShowControls: =false
            X: =560
            Y: =420
      - vid2:
          Control: Video@2.4.2
          Properties:
            ShowControls: =false
            X: =40
            Y: =490
      - aud3:
          Control: Audio@2.3.1
          Properties:
            AutoStart: =true
            OnEnd: =Set(a3e, a3e + 1)
            OnPause: =Set(a3p, a3p + 1)
            OnStart: =Set(a3s, a3s + 1)
            Width: =380
            X: =540
            Y: =120
      - aud4:
          Control: Audio@2.3.1
          Properties:
            Loop: =true
            OnEnd: =Set(a4e, a4e + 1)
            OnPause: =Set(a4p, a4p + 1)
            OnStart: =Set(a4s, a4s + 1)
            Width: =380
            X: =540
            Y: =195
      - aud5:
          Control: Audio@2.3.1
          Properties:
            OnStart: =Set(a5s, a5s + 1)
            StartTime: =2
            Width: =380
            X: =540
            Y: =270
      - vid3:
          Control: Video@2.4.2
          Properties:
            AutoStart: =true
            Height: =120
            OnEnd: =Set(v3e, v3e + 1)
            OnPause: =Set(v3p, v3p + 1)
            OnStart: =Set(v3s, v3s + 1)
            Width: =200
            X: =940
            Y: =120
      - vid4:
          Control: Video@2.4.2
          Properties:
            Height: =120
            Loop: =true
            OnEnd: =Set(v4e, v4e + 1)
            OnPause: =Set(v4p, v4p + 1)
            OnStart: =Set(v4s, v4s + 1)
            Width: =200
            X: =1150
            Y: =120
      - vid5:
          Control: Video@2.4.2
          Properties:
            Height: =120
            OnStart: =Set(v5s, v5s + 1)
            StartTime: =2
            Width: =200
            X: =940
            Y: =250
      - vid6:
          Control: Video@2.4.2
          Properties:
            ClosedCaptionsUrl: ="https://example.com/sous-titres.vtt"
            Height: =120
            Image: =SampleImage
            Width: =200
            X: =1150
            Y: =250
      - vid7:
          Control: Video@2.4.2
          Properties:
            Height: =120
            Image: =SampleImage
            ImagePosition: =ImagePosition.Fit
            Width: =200
            X: =1150
            Y: =380
      - bCp2:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =36
            OnSelect: |-
              =Copy(JSON({a3T: aud3.Time, a3P: aud3.Paused, a3s: a3s, a3p: a3p, a3e: a3e, a4T: aud4.Time, a4P: aud4.Paused, a4s: a4s, a4p: a4p, a4e: a4e, a5T: aud5.Time, a5P: aud5.Paused, a5s: a5s, v3T: vid3.Time, v3P: vid3.Paused, v3s: v3s, v3p: v3p, v3e: v3e, v4T: vid4.Time, v4P: vid4.Paused, v4s: v4s, v4p: v4p, v4e: v4e, v5T: vid5.Time, v5P: vid5.Paused, v5s: v5s}))
            Text: ="cp2"
            Width: =120
            X: =1090
            Y: =70
```

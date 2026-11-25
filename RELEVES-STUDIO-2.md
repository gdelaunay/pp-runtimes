# Relevés Studio — fiche 2 : médias, stylet, PDF, 3D, capteurs

- **Date** : 25/11/2026
- **Studio** : v3.26112.12.388306728
- **Lieu** : app « Relevés » (tablette 1366×768, fr-FR), écran `scrMedias` ; player web publié.
- **Navigateur** : Chrome (profil chrome-devtools, lecture CDP de l'iframe `runtime-app.powerplatform.com`), fenêtre de 1243 px de large : échelle de l'app 0,90996. Toutes les tailles sont en px d'app.
- **Thème** : thème par défaut de l'app (classique).
- **Méthode** : contrôles posés par le volet Insérer (défauts de Studio), puis l'écran est recollé en YAML avec les mêmes contrôles, repositionnés et munis de `DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)`, plus des boutons de bascule et de copie (annexe). Valeurs : `Copy(JSON(…))` lu dans le presse-papiers. Les contrôles binaires sont copiés avec `JSONFormat.IncludeBinaryData`.
- **Légende des verdicts** : ✅ vu et conforme à la fiche ; ➕ fait nouveau ; ❌ contredit ; ⛔ non relevé ou impossible.

## Défauts posés par le volet Insérer

| Contrôle (volet) | `Control:` | Ce que Studio écrit ou affiche à l'insertion |
|---|---|---|
| Objet 3D | `ViewIn3D@1.2.23` | `Source` = `"https://raw.githubusercontent.com/microsoft/experimental-pcf-control-assets/master/default_cube.glb"` ; `AltText` = « Exemple de cube d'objet 3D ». Bandeau : « Définissez la propriété source pour ajouter facilement du contenu 3D. La source peut être une URL, une pièce jointe ou un contenu multimédia d'un connecteur de données. Cliquez pour en savoir plus. » |
| Entrée du stylo | `PenInput@2.3.0` | `BorderColor: =RGBA(0, 18, 107, 1)` ; 368×230 ; Mode « Dessiner » |
| Visionneuse PDF (expérimental) | `PDFViewer@2.5.0` | `Document` = `SamplePdf` ; 640×480 (catalogue : 300×300) ; « Afficher les contrôles » désactivé |
| Visionneuse PDF (Contrôles mobiles, Aperçu) | `NativePdfViewer@1.0.0` | 200×44 ; libellé « Ouvrir le PDF » ; Taille maximale 50 ; cache activé |
| Caméra | `Camera@2.4.0` | `BorderColor: =RGBA(0, 18, 107, 1)`, `Camera: =0` ; 400×300 |
| Microphone | `Microphone@2.2.0` | `BorderColor`, `Color` blanc, `Fill: =RGBA(56, 96, 178, 1)`, `HoverColor` blanc, `HoverFill: =ColorFade(RGBA(56, 96, 178, 1), -20%)` ; 120×120 |
| Lecteur de code-barres | `BarcodeReader@1.0.25` | 280×70 ; Texte « Lecteur de code-barres ». Bandeau : « La lecture de codes-barres n'est disponible que sur les appareils compatibles. Certains appareils peuvent uniquement prendre en charge des fonctionnalités limitées. Des exemples de résultats sont fournis pour vous aider à tester votre application pendant la création. Cliquez ici pour en savoir plus. » |
| Géolocalisation (Aperçu) | `Geolocation@1.0.0` | 200×64 ; intervalle 30000, filtre 10, fond `#FFFFFF` |
| Entrée au stylet (Aperçu) | `NativePenInput@1.0.0` | 180×44 ; « Capturer le dessin » ; fond `#FFFFFF`, trait `#000000` |
| Éditeur de texte enrichi | `RichTextEditor@2.7.1` | `BorderColor: =RGBA(0, 18, 107, 1)` ; 515×158 (catalogue : 579×222) ; Taille de police 11 |

Chaque insertion décale le contrôle de 20 px (40,40 ; 60,60 ; …).

## 1. ViewIn3D

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 1.1 | Arbre | défauts | `div.customControl.Microsoft.ViewIn3D` 400×400 > `div` (relative) > `canvas[role=img][tabindex=0]` (398,9×398,9, attributs 363×363 px écran, `data-engine="Babylon.js v5.0.0-alpha.62"`, contexte WebGL2) + `div[role=alert]` vide + 10 boutons clavier + bouton Réinitialiser | DOM | ➕ |
| 1.2 | Libellé du canvas | défauts | `aria-label` = « Canevas interactif pour afficher et manipuler un modèle 3D, avec le texte de remplacement : Exemple de cube d'objet 3D. » | DOM | ➕ |
| 1.3 | Cube filaire et points bleus | défauts | dessinés dans le canvas WebGL : aucun nœud DOM. Quatre points bleus visibles sur la capture (trois au centre, un sur l'arête gauche) | note visuelle | ✅ |
| 1.4 | Boutons clavier (10) | défauts | `button` transparents, sans bordure, 2,5×5 ou 5×5 px, `position:absolute`, placés aux bords. Titres, dans l'ordre DOM : « Faire pivoter le modèle dans le sens des aiguilles d’une montre » (0,0), « Effectuer un zoom arrière sur le modèle » (190,0), « Déplacer le modèle vers le haut » (210,0), « Faire pivoter le modèle dans le sens inverse des aiguilles d’une montre » (395,0), « Déplacer le modèle vers la gauche » (0,200), « Déplacer le modèle vers la droite » (395,200), « Faire pivoter le modèle vers l’avant » (0,395), « Effectuer un zoom avant sur le modèle » (190,395), « Déplacer le modèle vers le bas » (210,395), « Faire pivoter le modèle vers l’arrière » (395,395). `border-radius` 5px sauf les deux rotations horizontales | DOM | ➕ |
| 1.5 | Action des boutons clavier | 3 clics sur zoom avant, 2 sur rotation horaire | le modèle grossit et tourne | capture | ➕ |
| 1.6 | Bouton Réinitialiser | défauts | un seul bouton visible : `button.ms-Button--primary`, rond 44×44 en (341,341), `border-radius` 22px, fond `rgb(0, 120, 212)`, bordure 1px de la même couleur, icône Fluent `Reset` 18px blanche ; `title` « Réinitialiser », texte lecteur d'écran « Rétablir le modèle à la position initiale » | DOM | ✅ |
| 1.7 | Survol / focus de Réinitialiser | survol + focus | fond et bordure `rgb(0, 90, 158)` | DOM | ➕ |
| 1.8 | Clic sur Réinitialiser | après zoom et rotation | le modèle revient à sa position initiale | capture | ✅ |
| 1.9 | Fond | défauts | aucun fond CSS sur le canvas ni sur son parent : le gris-bleu est peint dans le canvas (`BackgroundFill` = `RGBA(230, 235, 240, 1)` au catalogue) | DOM + note visuelle | ✅ |
| 1.10 | Modèle d'exemple | `Source` de Studio (`default_cube.glb`) | le cube filaire gris s'affiche | note visuelle | ✅ |
| 1.11 | D : Disabled | `varDM` = Disabled | DOM identique à Edit ; les boutons clavier agissent encore (zoom appliqué) | DOM + capture | ➕ |
| 1.12 | D : View | `varDM` = View | DOM identique à Edit | DOM | ➕ |

## 2. PenInput

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 2.1 | Arbre | défauts | `appmagic-borderfill-container` (bordure 2px solid `rgb(0, 18, 107)`, déborde de 1px) > `div.appmagic-inkControl` > `div.canvasDiv` > `canvas.appmagic-inkControl-draw-canvas` 368×230 (attributs 368×230) + `div.appmagic-inkControl-commandBar` | DOM | ➕ |
| 2.2 | Surface | défauts | aucun fond (`Fill` transparent) : on voit le fond de l'écran | DOM | ✅ |
| 2.3 | Barre d'outils | défauts | en bas, (0,170) 368×60, fond `rgb(0, 0, 0)`, flex. Groupe 1 (172 px de large, débute à x=48) : **Dessiner** (plume), **Gomme**, **Effacer tout** (croix), puis un séparateur 2×40 `rgb(166, 166, 166)` ; groupe 2 (x=220) : **Épaisseur** (4 traits horizontaux d'épaisseur croissante), **Couleur** (crayon + barre de couleur 30×5, fond noir, bordure 1px blanche). Boutons 50×60, sans `title` ni `aria-label` | DOM | ➕ |
| 2.4 | Bouton actif | Mode Draw | `div.button.active` : fond de l'icône `rgb(50, 50, 50)`, tracé SVG doré `rgb(194, 164, 112)` ; inactifs : fond noir, tracé blanc | DOM | ➕ |
| 2.5 | Menu Épaisseur | clic | panneau noir 269×58,5 hors du contrôle (`drop-content`) : `input[type=range]` (min 0, max 20, valeur 2) + champ texte blanc 43×35 « 2 » | DOM + capture | ➕ |
| 2.6 | Menu Couleur | clic | panneau noir 269×252 : 16 pastilles 33×33 (bordure 1px `rgb(166, 166, 166)`) : `rgb(192,0,0)`, `rgb(255,0,0)`, `rgb(197,90,17)`, `rgb(255,192,0)`, `rgb(255,242,0)`, `rgb(146,208,80)`, `rgb(0,176,80)`, `rgb(0,176,240)`, `rgb(0,112,192)`, `rgb(0,32,96)`, `rgb(112,48,160)`, `rgb(127,127,127)`, `rgb(69,69,69)`, `rgb(0,0,0)` (sélectionnée : bordure 2px blanche), `rgb(255,255,255)`, transparent ; puis un curseur d'opacité (min 0, max 1, pas 0,1, valeur 1) + champ « 1 » | DOM + capture | ➕ |
| 2.7 | Trait | dessin fait par l'utilisateur | noir `rgb(0, 0, 0)` opaque, anti-crénelé, environ 2 px d'épaisseur (3 px coupés en travers d'un trait oblique) | pixels du canvas | ✅ |
| 2.8 | Sortie `Image` | `Copy(JSON(PenInput1.Image, JSONFormat.IncludeBinaryData))` | `"data:image/png;base64,iVBORw0KGgo…"` : PNG 368×230 (en-tête IHDR 0x170 × 0xE6) | Copy | ✅ |
| 2.9 | `Mode` = Erase | `varPen` = 1 | le bouton Gomme devient actif (fond `rgb(50, 50, 50)`, tracés dorés), Dessiner redevient inactif | DOM | ✅ |
| 2.10 | `Mode` = Select | `PenMode.Select` | refusé par Studio : « Le nom n'est pas valide. « Select » n'est pas reconnu. » | Studio | ⛔ |
| 2.11 | D : Disabled | `varDM` = Disabled | la barre prend la classe `disabled` et `opacity: 0.35` ; le reste est inchangé | DOM + capture | ✅ |
| 2.12 | D : View | `varDM` = View | bordure à 0px (le contrôle perd son cadre) ; barre en classe `readonly`, sans opacité réduite : elle reste visible, pleine | DOM + capture | ➕ |

## 3. PDFViewer (expérimental)

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 3.1 | Arbre | défaut (`SamplePdf`) | `appmagic-borderfill-container` (bordure 0px `rgb(0, 0, 0)`) > `div.appmagic-webviewpdfviewer-container` (fond `rgba(0, 0, 0, 0.498)`, flex) > `div.appmagic-webviewpdfviewer-host` > `iframe.replace-with-placeholder-in-preview` 640×480 vers `content.powerapps.com/…/ctrllib/pdfViewer/webViewPdfViewer/viewer/web/viewer.html?…&showControls=false&showPasswordPrompt=true&isDisabled=false` | DOM | ➕ |
| 3.2 | Moteur | défaut | PDF.js 4.3.136 (console) ; `html.is-dark`, `body.no-toolbar` | DOM + console | ➕ |
| 3.3 | Barre | défaut (`ShowControls` faux) | aucune barre : `#toolbarContainer` en `display:none` (fond `rgb(56, 56, 61)` s'il était affiché), aucun bouton visible, pas de numéro de page ni de zoom | DOM | ✅ |
| 3.4 | Fond et pages | défaut | fond de l'iframe transparent : on voit le gris `rgba(0,0,0,0.498)` du conteneur. Pages blanches 589×589 en (18,8), bordure 2px `rgba(0, 0, 0, 0.15)`, espacées de 8 px ; zoom `page-width` ; barre de défilement verticale à droite | DOM + capture | ✅ |
| 3.5 | Contenu `SamplePdf` | défaut | 3 pages ; page 1 « Lorem ipsum dolor sit amet, … », page 2 « Nunc viverra imperdiet enim. … » | DOM | ➕ |
| 3.6 | Sorties | `SamplePdf`, page 1 affichée | `{"CurrentFindText":"","CurrentPage":0,"PageCount":3}` | Copy | ➕ |
| 3.7 | Sans `Document` | `Document` = `Blank()` | le document précédent reste affiché ; `body` passe en classe `loading` ; sorties `{"CurrentFindText":"","CurrentPage":0,"PageCount":3}`. Rendu « vierge » depuis le chargement : non obtenu (le passage à Blank se fait après `SamplePdf`) | DOM + Copy | ⛔ |
| 3.8 | `Document` = dummy.pdf (w3.org) | URL de la fiche | échec CORS (console : « Access to XMLHttpRequest at '…dummy.pdf' from origin 'https://apps.powerapps.com' has been blocked by CORS policy ») | console | ⛔ |
| 3.9 | Message d'échec | même URL | calque `div.appmagic-webviewpdfviewer-overlay.invalid-document` 640×480, fond `rgb(72, 72, 72)` : « Impossible d'ouvrir le fichier PDF » (blanc, 32px, gras) puis le lien « Ouvrir dans mon navigateur à la place » (`rgb(173, 216, 230)`, 24px, souligné). Le calque paraît après un délai ; l'iframe reste dessous, sans `tabindex` | DOM + capture | ✅ |
| 3.10 | Sorties après échec | même URL | `{"CurrentFindText":"","CurrentPage":0,"PageCount":3}` (valeurs précédentes conservées) | Copy | ➕ |
| 3.11 | Retour à `SamplePdf` | `varPdf` = 0 | Lorem réaffiché ; sorties lues d'abord `PageCount` 0, puis 3 | Copy | ➕ |
| 3.12 | D : Disabled | `varDM` = Disabled | bordure `rgb(102, 102, 102)` ; conteneur en classe `disabled` ; calque `div.appmagic-webviewpdfviewer-click-eater.disabled` 640×480, fond `rgba(255, 255, 255, 0.01)` ; rendu visuellement identique | DOM + capture | ➕ |
| 3.13 | D : View | `varDM` = View | identique à Edit (ni calque ni classe `disabled`) | DOM | ➕ |

## 4. Camera

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 4.1 | Arbre | défauts | `appmagic-borderfill-container` (bordure 0px `rgb(0, 18, 107)`) > `button.appmagic-camera[aria-label="Prendre une photo"]` 400×300 (inline-block, curseur pointeur) > `div.appmagic-camera-stream` + 3 `div` vides | DOM | ➕ |
| 4.2 | R avant autorisation, refusée par l'utilisateur | Edit | zone vide (fond de l'écran visible), aucun message, aucune `video` ; permission `camera` = `prompt` | DOM + capture | ➕ |
| 4.3 | Clic, autorisation refusée | Edit | focus : bordure 4px solid `rgb(0, 18, 107)` (déborde de 2px) ; `Photo` = `""` | DOM + Copy | ➕ |
| 4.4 | Message de refus | Disabled ou View, autorisation refusée | `div.appmagic-no-camera` 400×300, fond `rgb(0, 0, 0)`, texte blanc 16px centré : « Votre caméra n’est pas configurée correctement, est en cours d’utilisation ou est mal configurée par le créateur de l’application. » ; en Edit, ce message ne s'affiche pas | DOM + capture | ➕ |
| 4.5 | R après autorisation | Edit | `video.appmagic-camera-video` 400×300 (absolue, flex), flux 640×480, `object-fit: contain`, sans miroir (`transform: none`) | DOM + capture | ✅ |
| 4.6 | Sortie `Photo` | `Copy(JSON(Camera1.Photo, JSONFormat.IncludeBinaryData))` après un clic | `"data:image/png;base64,iVBORw0KGgo…"` : PNG 640×480 | Copy | ✅ |
| 4.7 | D : Disabled | autorisation accordée | le flux s'arrête ; bouton `disabled`, `aria-label` = le message 4.4 ; `div.appmagic-camera-video-disabled` (fond `rgba(0, 0, 0, 0.1)`) + `div.appmagic-no-camera` noir avec le message 4.4 | DOM + capture | ➕ |
| 4.8 | D : View | autorisation accordée | identique à Disabled | DOM | ➕ |

## 5. Microphone

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 5.1 | Arbre et repos | défauts | `appmagic-borderfill-container` (fond `rgb(56, 96, 178)`, bordure 0px `rgb(0, 18, 107)`) > `button.appmagic-microphone[aria-label="Démarrer l'enregistrement"]` 120×120, blanc > `div.appmagic-microphone-center` (flex) > ligne d'icône (35 de large) avec trois `img` dont une seule visible : `microphone_rest_icon.svg` 35×35 en (42,25) ; libellé « Démarrer » 130×30 en (-5,85), 13,33px, padding `0 5px` ; barre `div.appmagic-microphone-bar` 120×5 en bas, `rgb(69, 69, 69)` | DOM + capture | ✅ |
| 5.2 | Survol + focus | clic avant autorisation | fond `rgb(44, 76, 142)` ; bordure 4px `rgb(38, 53, 129)` (déborde de 2px) | DOM | ➕ |
| 5.3 | Pendant l'enregistrement | autorisation accordée, 1 clic | `aria-label` « Arrêter l'enregistrement » ; icône `microphone_stop_icon.svg` ; libellé = compteur `00:00:07` ; barre en classe `appmagic-microphone-bar-active`, `rgb(237, 28, 36)` ; fond `rgb(56, 96, 178)` | DOM | ✅ |
| 5.4 | Après arrêt | 2ᵉ clic | retour à « Démarrer », icône de repos, barre grise ; aucun élément `audio` | DOM | ➕ |
| 5.5 | Sortie `Audio` | `Copy(JSON(Microphone1.Audio, JSONFormat.IncludeBinaryData))` | `"data:audio/webm;base64,GkXfo…"` : WebM (EBML), pas OGG | Copy | ❌ |
| 5.6 | D : Disabled | `varDM` = Disabled | fond `rgb(119, 119, 119)` ; bordure `rgb(56, 56, 56)` ; textes `rgb(186, 186, 186)` ; bouton `disabled` ; icône `microphone_disabled_icon.svg` (micro barré rouge) ; libellé « Indisponible » | DOM + capture | ✅ |
| 5.7 | D : View | `varDM` = View | fond `rgb(56, 96, 178)` et textes blancs comme en Edit, mais le bouton reste `disabled`, avec l'icône barrée et le libellé « Indisponible » | DOM + capture | ➕ |

## 6. BarcodeReader

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 6.1 | Arbre | défauts | composant de code (`div.customControl.Microsoft.BarcodeReader`) 280×70 > `div` (fond `rgb(56, 96, 178)`, bordure 2px `rgb(47, 81, 151)`, rayon 10px) > `div` (même fond, rayon 10px) > `table` (padding 5px) > `td` + `button[aria-label="Lecteur de code-barres"]` 278×68 au-dessus | DOM | ➕ |
| 6.2 | Texte du bouton | défauts | « Lecteur de code-barres » : blanc, 26,67px (20pt), graisse 600, sur deux lignes, centré | DOM + capture | ✅ |
| 6.3 | Message au clic | Edit | pas de message dans le contrôle ; bandeau jaune de la page hôte : « Pour lire les codes-barres, ouvrez cette application dans l’application mobile Power Apps sur un appareil compatible. Cliquez ici pour voir la configuration requise de l’appareil et pour obtenir plus d’informations. » | DOM (page hôte) + capture | ✅ |
| 6.4 | D : Disabled | `varDM` = Disabled | fonds `rgb(244, 244, 244)`, bordure `rgb(166, 166, 166)`, texte `rgb(166, 166, 166)` ; bouton `disabled`, curseur `not-allowed` | DOM + capture | ✅ |
| 6.5 | D : View | `varDM` = View | identique à Edit (bouton actif, curseur pointeur) | DOM | ➕ |

## 7. Geolocation

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 7.1 | Arbre | défauts | `div.geolocation-control` > `button.geolocation-toggle` 200×64 (fond blanc, bordure 1px `rgb(138, 136, 134)`, rayon 4px, padding `4px 10px`, flex) > ligne d'état (pastille 10×10 ronde `rgb(164, 38, 44)` + libellé 14,08px gras) + consigne 10px, opacité 0,75 | DOM | ➕ |
| 7.2 | Message au player web | défauts | au chargement, bouton désactivé « Vérification de l’état du suivi de la localisation en arrière-plan », puis **« Erreur de suivi »** / **« Appuyez pour réessayer. »** ; `aria-label` « Réessayer le suivi de la localisation en arrière-plan », `aria-pressed="false"` | DOM + capture | ✅ |
| 7.3 | Clic sur le bouton | Edit | aucune demande de position du navigateur ; message inchangé ; console : `[Geolocation] TRANSPORT Could not reach the native bridge while starting tracking: action not found for 'SendMessagePlugin' plugin: GeolocationExtension` | DOM + console | ➕ |
| 7.4 | Sorties | défauts | `{"accuracy":0,"altitude":0,"backgroundPermission":null,"errorCode":"STATUS_UNAVAILABLE","errorMessage":"Could not read the current tracking status from the native service. Reopen the screen to try again.","foregroundPermission":null,"heading":0,"isTracking":false,"latitude":0,"longitude":0,"notificationPermission":null,"speed":0,"timestampMs":"","trackingStatus":"error"}` | Copy | ✅ |

D (hors liste, relevé au passage) : Disabled et View identiques, bouton `disabled`, opacité 0,72, curseur `wait`.

## 8. NativePenInput, NativePdfViewer

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 8.1 | NativePenInput R | défauts | un seul `button[type=button]` 180×44 « Capturer le dessin » : fond `rgb(0, 120, 212)`, texte blanc 14px gras 600, rayon 4px, padding `10px 20px` | DOM | ✅ |
| 8.2 | NativePenInput : message | clic au player web | aucun message, aucune ligne en console | DOM + capture + console | ➕ |
| 8.3 | NativePdfViewer R | défauts | même bouton 200×44 « Ouvrir le PDF » (mêmes styles) | DOM | ✅ |
| 8.4 | NativePdfViewer : message | clic au player web | aucun message visible ; console : `[NativePdfViewer] Sending request - hasUrl: false …` puis `[NativePdfViewer] Bridge unavailable (not in PAM)` | console | ➕ |

D (hors liste, relevé au passage) : Disabled → `NativePenInput` gris `rgb(200, 198, 196)` ; `NativePdfViewer` reste bleu ; les deux boutons en `disabled`. View = Edit.

## 9. RichTextEditor

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 9.1 | Arbre | défauts | CKEditor 4.24.0-lts : `textarea` caché + `div#cke_editor1.cke` 515×158 (bordure 2px `rgb(0, 18, 107)`, padding 2px) > `div.cke_inner` (fond blanc) > `span.cke_top` 507×41 (fond `rgb(248, 248, 248)`, bordure basse 5px `rgb(209, 209, 209)`) + `div.cke_contents` 507×109 > `iframe.cke_wysiwyg_frame` (`title` « Rich Text Editor, ») | DOM | ➕ |
| 9.2 | Barre d'outils (compacte) | défauts | groupes séparés par des traits verticaux : **Format** (liste « Format de paragraphe », 130 px) ‖ **Gras (Ctrl+B)**, **Italique (Ctrl+I)**, **Souligné (Ctrl+U)** ‖ **Lien (Ctrl+K)**, **Supprimer le lien** ‖ **Supprimer la mise en forme** ‖ **Insérer/Supprimer une liste à puces**, **Insérer/Supprimer une liste numérotée** ‖ **Dérouler la barre d'outils** (« ⋯ »). Boutons 32×36 | DOM + capture | ✅ |
| 9.3 | Barre déroulée (masquée) | défauts | contient aussi Barré, Exposant, Indice, Couleur du texte, Couleur d'arrière-plan, Taille de police, Aligner à gauche, Centrer, Aligner à droite, Justifier, Augmenter le retrait, Diminuer le retrait, Enrouler la barre d'outils | DOM | ➕ |
| 9.4 | Zone d'édition | défauts | `body` : `sans-serif, Arial, Verdana, "Trebuchet MS", …`, 14,67px (11pt), couleur `rgb(51, 51, 51)`, interligne 23,47px, marge 0, padding `1px 20px`, fond blanc ; `p` : marge `14.6667px 0` ; contenu « Entrez du **texte enrichi** ici. » | DOM | ✅ |
| 9.5 | `HtmlText` | « test » en gras (Ctrl+B au clavier) | `"<p><strong>test</strong></p>"` | Copy | ✅ |
| 9.6 | D : Disabled | `varDM` = Disabled | DOM extérieur inchangé ; `body` en `contentEditable=false` ; tous les boutons en `cke_button_disabled`, `aria-disabled=true`, icônes à opacité 0,3 ; la barre reste affichée | DOM + capture | ✅ |
| 9.7 | D : View | `varDM` = View | identique à Disabled | DOM + capture | ➕ |

## 10. Barcode, BarcodeScanner (legacy, par collage)

| N° | Point | Réglage posé | Valeur lue | Méthode | Verdict |
|---|---|---|---|---|---|
| 10.1 | Collage `Control: Barcode` | YAML de la fiche | accepté | Studio | ✅ |
| 10.2 | Ligne `Control:` | — | `Control: Barcode@2.2.0` | Copier (arborescence) | ✅ |
| 10.3 | Volet de droite, Affichage | défauts | titre « SCANNEUR DE CODES-BARRES WEB » ; Type de code-barres « UPC » ; Caméra 0 ; Détection des codes… Activé ; Mode d'affichage « Modifier » ; Visible Activé ; Position 0,0 ; Taille 640×540 ; Bordure trait plein, 0, couleur foncée ; Taux d'analyse 20 ; Info-bulle vide | Studio | ✅ |
| 10.4 | Volet de droite, Avancé | défauts | `AccessibleLabel` `""`, `ContentLanguage` `""`, `Tooltip` `""`, `BarcodeType` `BarcodeType.Upc`, `BorderColor` `App.Theme.Colors.Darker40`, `BorderStyle` `BorderStyle.Solid`, `BorderThickness` 0, `Camera` 0, `DisplayMode` `DisplayMode.Edit`, `Height` 540, `ScanRate` 20, `ShowLiveBarcodeDetection` true, `Visible` true, `Width` 640, `X` 0, `Y` 0 | Studio | ✅ |
| 10.5 | Rendu dans Studio | défauts | bandeau gris en haut : « Basculer en mode Aperçu pour analyser un code-barres » | note visuelle | ➕ |
| 10.6 | R au player | défauts, caméra autorisée | `div.appmagic-camera.replace-with-placeholder-in-preview[aria-label="Scanneur de codes-barres"]` 640×540 > `div.appmagic-barcode-status` (1×1, lecteur d'écran) « Le lecteur de codes-barres est actif. Votre appareil photo recherche en continu des codes-barres. Le lecteur reste actif jusqu'à ce que vous quittiez cette page. » + `div.appmagic-barcode-notification` vide + `div.appmagic-camera-stream` > `video` 640×540 (flux 640×480, `object-fit: contain`) + `canvas.drawingBuffer` 720×540 en (-40,0) ; bordure 0px `rgb(12, 59, 94)` | DOM + capture | ➕ |
| 10.7 | D : Disabled | `varDM` = Disabled | statut « Le lecteur de code-barres n'est pas actif. » ; flux arrêté ; `div.appmagic-camera-video-disabled` (fond `rgba(0, 0, 0, 0.1)`) + `div.appmagic-no-camera` noir 640×540 avec le message de 4.4 en blanc 16px | DOM + capture | ➕ |
| 10.8 | D : View | `varDM` = View | identique à Disabled | DOM | ➕ |
| 10.9 | Message au clic | Edit | aucun message (notification vide, pas de bandeau hôte) | DOM | ➕ |
| 10.10 | Sortie `Text` | `Copy(JSON(Barcode1.Text))`, sans scan | `""` | Copy | ✅ |
| 10.11 | Collage `Control: BarcodeScanner` | YAML de la fiche | refusé : « Le type de contrôle barcodeScanner est déconseillé et n'est pas pris en charge pour le collage. » | Studio | ⛔ |
| 10.12 | Collage `Control: Classic/BarcodeScanner` | nouvel essai | refusé : « Un problème est survenu avec le code collé. Vérifiez le code et réessayez. » — détail : « (1,3) : error PA2102 : Unknown control type 'Classic/BarcodeScanner'. Possible suggestions: BarcodeScanner. » | Studio | ⛔ |
| 10.13 | BarcodeScanner b à f | — | non obtenu (collage refusé) | — | ⛔ |

## Hors périmètre

- Catalogue : tailles par défaut différentes à l'insertion par le volet (PDFViewer 640×480 au lieu de 300×300 ; RichTextEditor 515×158 au lieu de 579×222).
- PDFViewer : la barre PDF.js n'est pas relevée avec `ShowControls` = vrai (propriété hors liste).
- PDFViewer : PDF.js signale « Missing translations in fr: findbar, find_input, … zoom_out, zoom_in » (console).
- Microphone : trois `img` sont toujours présentes (repos, stop, désactivé), une seule affichée.
- Geolocation : `errorMessage` est en anglais au player fr-FR.
- La bannière hôte « This app is in a Developer environment. This is for development and test purposes only. » reste en anglais.
- Caméra et Barcode affichent le même message « Votre caméra n’est pas configurée correctement… » en Disabled et en View.

## État final

- `StartScreen` remis à `scrR6` (passé à `scrMedias` pour le relevé) ; app enregistrée. La version publiée démarre encore sur `scrMedias`.
- `scrMedias` gardé, avec Barcode1 et les boutons de relevé.
- Autorisations caméra et micro accordées au site du player dans le profil chrome-devtools : **à retirer** (non fait par l'agent).

## Annexe : YAML de `scrMedias`

```yaml
Screens:
  scrMedias:
    Properties:
      LoadingSpinnerColor: =RGBA(56, 96, 178, 1)
    Children:
      - ViewIn3D1:
          Control: ViewIn3D@1.2.23
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            X: =10
            Y: =10
      - PenInput1:
          Control: PenInput@2.3.0
          Properties:
            BorderColor: =RGBA(0, 18, 107, 1)
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            Mode: =If(varPen = 1, PenMode.Erase, PenMode.Draw)
            X: =420
            Y: =10
      - PdfViewer1:
          Control: PDFViewer@2.5.0
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            Document: =If(varPdf = 1, Blank(), varPdf = 2, "https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf", SamplePdf)
            Visible: =varPage <> 2
            X: =420
            Y: =280
      - PdfViewer2:
          Control: NativePdfViewer@1.0.0
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            X: =800
            Y: =164
      - Camera1:
          Control: Camera@2.4.0
          Properties:
            BorderColor: =RGBA(0, 18, 107, 1)
            Camera: =0
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            X: =10
            Y: =420
      - Microphone1:
          Control: Microphone@2.2.0
          Properties:
            BorderColor: =RGBA(0, 18, 107, 1)
            Color: =RGBA(255, 255, 255, 1)
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            Fill: =RGBA(56, 96, 178, 1)
            HoverColor: =RGBA(255, 255, 255, 1)
            HoverFill: =ColorFade(RGBA(56, 96, 178, 1), -20%)
            X: =1210
            Y: =10
      - BarcodeReader1:
          Control: BarcodeReader@1.0.25
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            X: =800
            Y: =10
      - Geolocation1:
          Control: Geolocation@1.0.0
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            X: =800
            Y: =90
      - PenInput2:
          Control: NativePenInput@1.0.0
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            X: =800
            Y: =218
      - RichTextEditor1:
          Control: RichTextEditor@2.7.1
          Properties:
            BorderColor: =RGBA(0, 18, 107, 1)
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
            Visible: =varPage = 2
            X: =420
            Y: =280
      - btnEdit:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Set(varDM, DisplayMode.Edit)
            Text: ="DM Edit"
            Width: =150
            X: =1210
            Y: =140
      - btnDis:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Set(varDM, DisplayMode.Disabled)
            Text: ="DM Disabled"
            Width: =150
            X: =1210
            Y: =174
      - btnView:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Set(varDM, DisplayMode.View)
            Text: ="DM View"
            Width: =150
            X: =1210
            Y: =208
      - btnPage:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Set(varPage, If(varPage = 2, 1, 2))
            Text: ="PDF / RTE"
            Width: =150
            X: =1210
            Y: =242
      - btnPdfDoc:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Set(varPdf, Mod(varPdf + 1, 3))
            Text: ="Doc " & varPdf
            Width: =150
            X: =1210
            Y: =276
      - btnPenMode:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Set(varPen, Mod(varPen + 1, 3))
            Text: ="Pen " & varPen
            Width: =150
            X: =1210
            Y: =310
      - btnCpPen:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Copy(JSON(PenInput1.Image, JSONFormat.IncludeBinaryData))
            Text: ="Copy Pen"
            Width: =150
            X: =1210
            Y: =344
      - btnCpPdf:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: |-
              =Copy(JSON({CurrentPage: PdfViewer1.CurrentPage, PageCount: PdfViewer1.PageCount, CurrentFindText: PdfViewer1.CurrentFindText}))
            Text: ="Copy PDF"
            Width: =150
            X: =1210
            Y: =378
      - btnCpPhoto:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Copy(JSON(Camera1.Photo, JSONFormat.IncludeBinaryData))
            Text: ="Copy Photo"
            Width: =150
            X: =1210
            Y: =412
      - btnCpAudio:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Copy(JSON(Microphone1.Audio, JSONFormat.IncludeBinaryData))
            Text: ="Copy Audio"
            Width: =150
            X: =1210
            Y: =446
      - btnCpGeo:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: |-
              =Copy(JSON({accuracy: Geolocation1.accuracy, altitude: Geolocation1.altitude, backgroundPermission: Geolocation1.backgroundPermission, errorCode: Geolocation1.errorCode, errorMessage: Geolocation1.errorMessage, foregroundPermission: Geolocation1.foregroundPermission, heading: Geolocation1.heading, isTracking: Geolocation1.isTracking, latitude: Geolocation1.latitude, longitude: Geolocation1.longitude, notificationPermission: Geolocation1.notificationPermission, speed: Geolocation1.speed, timestampMs: Geolocation1.timestampMs, trackingStatus: Geolocation1.trackingStatus}))
            Text: ="Copy Geo"
            Width: =150
            X: =1210
            Y: =480
      - btnCpRte:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Copy(JSON(RichTextEditor1.HtmlText))
            Text: ="Copy RTE"
            Width: =150
            X: =1210
            Y: =514
      - Barcode1:
          Control: Barcode@2.2.0
          Properties:
            DisplayMode: =If(IsBlank(varDM), DisplayMode.Edit, varDM)
      - btnCpBarcode:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =30
            OnSelect: =Copy(JSON(Barcode1.Text))
            Text: ="Copy Barcode"
            Width: =150
            X: =1210
            Y: =548
```

# Fiche : contrôles et fonctions remisés

Les 36 contrôles du catalogue (`canvas/reference/controls.json`) que le front ne rend pas encore, hors non supportés ([support](canvas/docs/fr/support.md#non-rendu)), plus les fonctions sans équivalent local, triés par nature. Chaque catégorie a son propre plan de travail. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) : libellés entre guillemets, catégorie du volet entre parenthèses ;
- le player web, relevé le 20/11/2026 ([RAPPORT-PLAYER-WEB.md](RAPPORT-PLAYER-WEB.md)) : textes exacts des bandeaux et rendu des contrôles ;
- les défauts de cinq modernes, relevés le 20/11/2026 ([RAPPORT-DEFAUTS.md](RAPPORT-DEFAUTS.md)).

## Ordre d'implémentation

1. Encart des non supportés (catégorie 0), puis composant bandeau du player (gris, rose, jaune, avec croix de fermeture), commun aux catégories 1 et 3.
2. Comportements relevés : boutons MR, `DataWedgeScanner`, `ReadNFC`, `ShowHostInfo`.
3. Formes, `Audio`, `Video`.
4. `PenInput`, `PDFViewer`, et leurs natifs `NativePenInput`, `NativePdfViewer`.
5. `Camera`, `Microphone`, lecteurs de code-barres, `Geolocation`.
6. Modernes : défauts reportés au catalogue, puis rendu.
7. `Table`, `RichTextEditor`.
8. `ViewIn3D`, fonction `PDF`, `Import` et `Export`.
9. Graphiques (catégorie 5), après une étude.

## 0. Encart des non supportés

Un contrôle non supporté s'affiche aujourd'hui comme un type inconnu (emprise annotée `nom · type`). À remplacer par un encart « Le composant <type> n'est pas supporté pour le moment » (message traduit, `en.json`).

## 1. Natifs mobiles

Ils ne marchent que dans l'app mobile. Ceux qui ont un équivalent dans le navigateur, on les fait marcher (écart assumé, à documenter dans [support](canvas/docs/fr/support.md#écarts-assumés)) ; les autres, on reproduit le comportement du player web.

### Implémentés dans le navigateur

| Élément | Équivalent navigateur | Source |
|---|---|---|
| `BarcodeReader` (« Lecteur de code-barres », Média), `Barcode`, `BarcodeScanner` (legacy, absents du volet) | Caméra et API `BarcodeDetector` (Chrome, Edge). Le player web n'en scanne pas : avertissement « some features of the app won't work » | [barcode reader](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-barcodereader), [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Geolocation` (« Géolocalisation », Contrôles mobiles, Aperçu) | API de géolocalisation du navigateur | volet Insérer |
| `NativePenInput` (« Entrée au stylet », Contrôles mobiles, Aperçu) | Rendu de `PenInput` (catégorie 4) | volet Insérer |
| `NativePdfViewer` (« Visionneuse PDF », Contrôles mobiles, Aperçu) | Rendu de `PDFViewer` (catégorie 4) | volet Insérer |

### Comportement du player web reproduit

| Élément | Comportement relevé sur le player web |
|---|---|
| `DataWedgeScanner` (« Scanner DataWedge », Contrôles mobiles, Aperçu) | Rien d'affiché : emprise transparente, aucun message, rien au clic |
| `ReadNFC` (fonction) | Gestion des erreurs active : erreur « Échec de ReadNFC : la lecture de la balise n’est pas prise en charge dans le navigateur Web. », sans bandeau. Désactivée : même texte dans un bandeau rose d'erreur, retour vide |
| `ShowHostInfo(HostInfo.OfflineSync)` (fonction) | Bandeau gris avec croix : « La page de statut hors connexion s’applique uniquement lors de l’exécution de l’application sur un lecteur mobile ou Windows. », quel que soit le réglage des erreurs |

## 2. Navigateur, avec des conditions

Ils fonctionnent dans le navigateur, sauf sur certaines plateformes. Chez nous, partout où le navigateur le permet ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)) : pas d'avertissement à reproduire.

| Élément | Restriction du player | Source |
|---|---|---|
| `Camera` (« Caméra », Média) | Pas dans le navigateur sur iOS | [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Microphone` (« Microphone », Média) | Edge Chromium, Chrome, Firefox, Android, iOS uniquement ; enregistrement en OGG dans le navigateur | [microphone](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-microphone) |

## 3. Réalité mixte

Ils demandent un appareil de réalité augmentée. Comportement du player web relevé :

| Élément | Rendu | Au clic : bandeau jaune avec croix |
|---|---|---|
| `ViewInMR` (« Afficher dans MR ») | Bouton bleu, icône de cube, « Afficher en MR » | « Pour afficher cet objet dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations. » |
| `ViewShapeInMR` (« Afficher la forme dans MR ») | Bouton bleu, icône de cube, « Placer un cube » | Même texte que `ViewInMR` |
| `MeasureInMR` (« Mesurer en MR ») | Bouton bleu, icône de mesure, « Mesure en MR » | « Pour effectuer une mesure dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations. » |
| `AnnotateInMR` (« Notation dans MR ») | Bouton bleu, icône, « Majoration dans MR » | « Pour marquer votre espace, ouvrez cette application dans l’application mobile Power Apps sur un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations. » |

`ViewIn3D` (« Objet 3D », Média) marche dans le player web : modèle 3D qui tourne au glisser, boutons pivoter, zoom, déplacer, « Réinitialiser » ; sans source, carré gris-bleu avec un cube filaire.

## 4. Rendu local, à implémenter

Rien ne les bloque, ils ont simplement été remis à plus tard.

- Formes : `Triangle` (dont « Triangle rectangle »), `PartialCircle`, `Star`, `Octagon`, `Pentagon`, `Hexagon` (legacy : absent du volet, rendu sans relevé, comme les autres formes)
- `PenInput` (« Entrée du stylo »), `RichTextEditor`
- `Audio`, `Video`
- `PDFViewer` (« Visionneuse PDF », Média, expérimental) : `Document` accepte une URL (HTTPS, accès anonyme, CORS autorisé, d'après la [doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-pdf-viewer)) ou du base64
- `PDF` (fonction expérimentale, [doc](https://learn.microsoft.com/power-platform/power-fx/reference/function-pdf)) : blob PDF de l'écran visible, d'un conteneur ou d'une galerie verticale, généré sur l'appareil, pour `PDFViewer`, une pièce jointe ou un flux. Après `PDFViewer`
- `Import`, `Export` ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import)) : une collection écrite dans un `Data.zip`, relu par `Import` (`Data`). Le player web ne gère pas l'export ; on l'implémente quand même ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)). À relever : le format d'un vrai `Data.zip`, exporté depuis l'app mobile, pour lire et écrire les mêmes fichiers
- Modernes : `ModernAttachments` (« Pièces jointes », Aperçu), `ModernCardGallery` (« Galerie de cartes », Aperçu), `ModernMetricCard` (« Carte de mesures », Aperçu), `ModernAvatarGroup` (« Groupe d'avatars », Aperçu), `ModernPersona` (« Persona », Aperçu). Défauts des quatre derniers relevés, à reporter au catalogue avant de les rendre.
- `Table` (« Table », Disposition, Aperçu), défauts relevés.

## 5. Graphiques

`BarChart` (« Histogramme »), `PieChart`, `LineChart`, `Legend`. Chaque entrée du volet insère un groupe titre (`Label`) + graphique + légende. À étudier avant de les rendre (bibliothèque ou SVG maison).

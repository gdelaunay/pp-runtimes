# Fiche : contrôles et fonctions remisés

Tri des remisés de [canvas/ROADMAP.md](canvas/ROADMAP.md#frontend-à-rendre) par nature, d'après Microsoft Learn. Chaque catégorie a son propre plan de travail.

## 1. Natifs mobiles : relever le comportement sur desktop

Ces contrôles et fonctions ne marchent que dans l'app mobile. Sur desktop, il suffit de relever et de reproduire leur comportement d'erreur ; on ne les implémente pas.

| Élément | Comportement documenté hors mobile | Source |
|---|---|---|
| Barcode reader (et Barcode scanner retiré) | Pas de scan dans le navigateur ; avertissement « some features of the app won't work ». En mode Scan Inline, Studio affiche un encadré « ne marche que sur mobile » | [barcode reader](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-barcodereader), [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations), [optimize for devices](https://learn.microsoft.com/power-apps/mobile/optimize-for-devices-controls#device-optimized-properties) |
| `ReadNFC` | Erreur si la gestion des erreurs au niveau des formules est active ; sinon message à l'utilisateur et enregistrement vide | [ReadNFC](https://learn.microsoft.com/power-platform/power-fx/reference/function-readnfc) |

À relever : le texte exact de l'avertissement et du message, l'endroit où ils s'affichent, et le rendu du contrôle dans le player web.

## 2. Navigateur, avec des conditions

Ils fonctionnent dans le navigateur, sauf sur certaines plateformes. Hors support, le player affiche le même avertissement.

| Élément | Restriction | Source |
|---|---|---|
| Camera | Pas dans le navigateur sur iOS | [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| Microphone | Edge Chromium, Chrome, Firefox, Android, iOS uniquement ; enregistrement en OGG dans le navigateur | [microphone](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-microphone) |
| Web barcode scanner (expérimental, obsolète) | Edge, Chrome, Firefox, Opera | [web barcode scanner](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-barcodescanner) |

## 3. Service externe ou contenu intégré

Ils dépendent d'un service Microsoft ou tiers.

- PowerBI (tuile) ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-power-bi-tile))
- StreamVideo ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-stream-video))
- PowerVirtualAgentsChat
- SalesNavigatorAccount, SalesNavigatorLead
- FormsPro

Messages de Studio à l'insertion (relevés le 20/11/2026) :
- **IA, Saisie d'adresse, Carte** : « Il s'agit d'un composant Premium » ; pour l'IA, « Un utilisateur qui se sert d'une application contenant ce composant doit avoir une licence AI Builder. »
- **Traitement de formulaires** : ouvre le volet « Modèles IA », avec « Nous n'avons trouvé aucun modèle de traitement de formulaires publié. »
- **Saisie d'adresse** : « Impossible d'afficher les résultats de l'adresse. Pour les afficher, activez les services de carte et d'adresse complets dans le centre d'administration. »
- **Vignette Power BI** : ouvre le volet de choix d'une source de données.

## 4. Rendu local, à implémenter

Rien ne les bloque, ils ont simplement été remis à plus tard.

- Charts : BarChart, LineChart, PieChart, Legend
- Formes : Triangle, Pentagon, Hexagon, Octagon, Star, PartialCircle
- PenInput, RichTextEditor
- Audio, Video
- PDFViewer : `Document` accepte une URL (HTTPS, accès anonyme, CORS autorisé, d'après la [doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-pdf-viewer)) ou du base64
- ModernAttachments, EntityForm
- Export et import : à vérifier, la doc renvoie à des limitations propres ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import#limitations))

## 5. Fonctions liées à l'hôte ou à la plateforme

- `PDF` (expérimentale : rendu d'un écran ou d'un conteneur)
- `ShowHostInfo`
- `AI*` (modèles d'IA de Power Platform)
- `Dataverse.Unmask` (colonnes masquées)

## Absents de la doc officielle : à relever dans Studio

Leur catégorie reste à déterminer.

- Geolocation
- DataWedgeScanner (probablement les scanners Zebra, donc catégorie 1)
- IoTDeviceManager
- NativePdfViewer, NativePenInput (le nom suggère les contrôles natifs de l'optimisation pour appareils, donc catégorie 1)
- SpeechControl

# Rapport : contrôles et fonctions mobiles dans le player web

- Date : 2026-11-20
- Studio : `/v3.26112.12.388306728/` (lu dans les ressources chargées par la page Studio ; l'URL de l'iframe n'est pas lisible depuis l'onglet)
- Réglages d'origine, notés avant tout changement :
  - Mises à jour > Mis hors service > « Désactiver la gestion des erreurs au niveau des formules » : Désactivé (gestion des erreurs active). L'entrée « Gestion des erreurs au niveau des formules » de la fiche porte ce nom dans Studio.
  - Mises à jour > Aperçu > « Optimiser pour les appareils » : Activé. L'entrée est dans Mises à jour, pas dans Général.
- Conditions : player web publié, Chrome desktop, écran `scrMobile`. Après chaque publication, « Actualiser » puis rechargement. Un bandeau fermé ne revient pas dans la même session : un seul contrôle testé par chargement de page.
- Lecture : captures d'écran et clics dans l'onglet connecté ; DOM de l'iframe du player lu par chrome-devtools pour A1 seulement.

## Liste A : contrôles

Message au chargement de l'app et à l'affichage de l'écran : aucun, hors le bandeau gris « This app is in a Developer environment. This is for development and test purposes only. » (en anglais, présent sur toute l'app).

| # | Rendu du contrôle | Message exact | Emplacement | Moment | Au clic |
|---|---|---|---|---|---|
| A1 Scanner DataWedge | rien affiché : 40 × 40 (px d'app), fond transparent (`rgba(0, 0, 0, 0)`), visible, contenant un seul `div` vide `aria-hidden` (`appmagic-datawedgescanner-headless`) | aucun | sans objet | sans objet | rien de visible |
| A2 Afficher dans MR | bouton bleu, icône de cube, texte « Afficher en MR » | « Pour afficher cet objet dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations. » | bandeau jaune sous la barre du player, avec une croix de fermeture | au clic | seulement ce bandeau |
| A3 Afficher la forme dans MR | bouton bleu, icône de cube, texte « Placer un cube » | même texte que A2 | bandeau jaune, idem | au clic | seulement ce bandeau |
| A4 Mesurer en MR | bouton bleu, icône de mesure, texte « Mesure en MR » | « Pour effectuer une mesure dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations. » | bandeau jaune, idem | au clic | seulement ce bandeau |
| A5 Notation dans MR | bouton bleu, icône, texte « Majoration dans MR » sur deux lignes | « Pour marquer votre espace, ouvrez cette application dans l’application mobile Power Apps sur un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations. » | bandeau jaune, idem | au clic | seulement ce bandeau |
| A6 Objet 3D | carré gris-bleu clair avec un cube filaire gris, trois points bleus verticaux au centre, bouton rond bleu (flèche circulaire) en bas à droite | aucun | sans objet | sans objet | clic sur la zone vide en haut du carré : rien noté. Cube testé à la main par l'utilisateur : l'objet 3D est affiché et tourne au glisser-déposer |

## Liste B : fonctions

| # | Gestion des erreurs | Message exact | Emplacement | Moment | `lblB` |
|---|---|---|---|---|---|
| B1 `ReadNFC` | active (état d'origine) | aucun message de bandeau | sans objet | sans objet | « Erreur : Échec de ReadNFC : la lecture de la balise n’est pas prise en charge dans le navigateur Web. » |
| B1 `ReadNFC` | désactivée | « Échec de ReadNFC : la lecture de la balise n’est pas prise en charge dans le navigateur Web. » | bandeau rose avec icône d'erreur rouge, sous la barre du player, à la place du bandeau « Developer environment » | au clic | « null » |
| B2 `ShowHostInfo` | active (état d'origine) | « La page de statut hors connexion s’applique uniquement lors de l’exécution de l’application sur un lecteur mobile ou Windows. » | bandeau gris sous le bandeau « Developer environment », avec une croix de fermeture | au clic | « ShowHostInfo fait » |
| B2 `ShowHostInfo` | désactivée | identique | identique | au clic | « ShowHostInfo fait » |

Studio a accepté les deux formules, sans message d'erreur.

## Hors périmètre

- Au chargement d'une version plus ancienne, le player affiche le bandeau « Vous utilisez une ancienne version de cette application. Actualisez pour utiliser la version la plus récente. » (bouton « Actualiser ») et « Une nouvelle version de cette application s’annonce. Nous vous informerons quand elle sera disponible. ».
- Studio, à l'insertion de A2, A3 et A6 : notification verte « Définissez la propriété source pour interagir avec le contenu 3D. La source peut être une URL, une pièce jointe ou un contenu multimédia d’un connecteur de données. Cliquez pour en savoir plus. » (pour A6, « … pour ajouter facilement du contenu 3D … »).
- Studio, à l'insertion de A4 et A5 : notification verte « La prise de mesures avec votre caméra est disponible sur les appareils compatibles avec la réalité mixte. Des exemples de résultats sont fournis pour vous aider à tester votre application pendant la création. Cliquez pour en savoir plus. »
- Studio, à l'insertion de A4 : volet « Sélectionner une source de données » (Dataverse, tables, connecteurs), fermé sans choix.
- Studio, à l'insertion de A1 : aucune notification ; propriétés par défaut `Decoders` = « EAN_8,EAN_13,UPC_A,UPC_E,CODE_128,CODE_39,CODE_93,CODABAR,QR_CODE,DATA_MATRIX,PDF_417,AZTEC,… », `Délai d'expiration` = 30000, `Nom du profil` = « PAM_DataWedgeScanner ».
- La formule `App.StartScreen` de l'app de relevés renvoyait à des écrans supprimés (`scrA`, `scrB`, `scrC`) : le player s'affichait vide. Remplacée par `scrMobile`.
- A6 expose onze boutons dans l'arbre d'accessibilité (pivoter, zoom avant et arrière, déplacer dans les quatre directions, « Réinitialiser ») et un canevas décrit par le texte de remplacement.
- Le bouton B1, posé à `Y = 400`, chevauche le contrôle A6 posé à `Y = 200`.

## État final

- « Désactiver la gestion des erreurs au niveau des formules » remis sur Désactivé ; « Optimiser pour les appareils » jamais touché (Activé). App enregistrée.
- Le player publié porte encore la version avec la gestion des erreurs désactivée (dernière publication) : une republication l'aligne.
- Écran `scrMobile` gardé, en tête de l'arborescence et en `App.StartScreen`.

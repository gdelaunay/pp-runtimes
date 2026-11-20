# Fiche de relevé : contrôles et fonctions mobiles dans le player web

**But** : ce que le player web affiche pour des contrôles et des fonctions qui ne marchent que sur mobile ou en réalité mixte. On veut le rendu du contrôle, et le texte exact et l'emplacement de chaque message. Rien d'autre.

**Interdits** :
- ne relever aucune propriété ni aucune sortie des contrôles ;
- ne rien tester hors de la liste ci-dessous ;
- ne modifier aucun fichier du dépôt ;
- ne créer ni app, ni table, ni connexion.

Hors de la liste, une remarque tient en une ligne dans « Hors périmètre », sans la creuser.

## Lieu

- Environnement **Développement**, app canvas « Relevés parité » (bac à sable, modifiable).
- Créer un écran dédié `scrMobile`.
- Méthode d'insertion et de collage : [.releves/studio.md](.releves/studio.md). Lecture du DOM du player : [.releves/dom.md](.releves/dom.md).
- Le relevé se fait sur le **player web publié**, dans Chrome sur desktop, pas dans l'aperçu de Studio.

## Méthode

1. Noter l'état d'origine de deux réglages : Paramètres > Mises à jour > « Gestion des erreurs au niveau des formules », et Paramètres > Général > « Optimiser pour les appareils ». Ne pas les changer, sauf à l'étape 4.
2. Sur `scrMobile`, insérer chaque contrôle de la liste A **par le volet Insérer**, sous son libellé. Les placer côte à côte sans les configurer.
3. Ajouter un bouton par fonction de la liste B, avec la formule donnée, et un `Label` `lblB` dont le texte vaut `resultat`.
4. Enregistrer, publier, ouvrir le player web et aller sur `scrMobile`. Pour chaque élément :
   - capture d'écran ;
   - texte exact de tout message : bannière, encadré, boîte de dialogue, notification ;
   - emplacement du message, et moment où il paraît : au chargement de l'app, à l'affichage de l'écran ou au clic sur le contrôle ;
   - pour les contrôles, cliquer une fois dessus et noter ce qui se passe.
5. Liste B seulement : refaire les clics avec la « Gestion des erreurs au niveau des formules » dans l'autre état, puis remettre l'état d'origine.

## Liste A : contrôles

| # | Libellé du volet | Catégorie du volet | Type |
|---|---|---|---|
| A1 | Scanner DataWedge | Contrôles mobiles | `DataWedgeScanner` |
| A2 | Afficher dans MR | Mixed Reality | `ViewInMR` |
| A3 | Afficher la forme dans MR | Mixed Reality | `ViewShapeInMR` |
| A4 | Mesurer en MR | Mixed Reality | `MeasureInMR` |
| A5 | Notation dans MR | Mixed Reality | `AnnotateInMR` |
| A6 | Objet 3D | Média | `ViewIn3D` |

## Liste B : fonctions

| # | Bouton, `OnSelect` |
|---|---|
| B1 | `Set(resultat, IfError(Text(JSON(ReadNFC())), "Erreur : " & FirstError.Message))` |
| B2 | `ShowHostInfo(HostInfo.OfflineSync); Set(resultat, "ShowHostInfo fait")` |

Les formules sont écrites en syntaxe en-US. Dans la barre de formule française, remplacer `,` par `;` et `;` par `;;`. Si Studio refuse une formule, noter son message exact et passer à la suite.

## Cas limites

- Si une entrée du volet est absente ou demande une source, une connexion ou une licence, noter le message exact et passer.
- Si un contrôle est rendu vide sans message, l'écrire tel quel (« rien affiché »), et noter sa taille et sa couleur de fond lues dans le DOM.
- Si un message s'affiche ailleurs que dans l'app (barre du player, console), le noter avec l'endroit.

## Livrable

Rapport `RAPPORT-PLAYER-WEB.md` à la racine. En tête : date, version de Studio (`/v3.xxxxx/` dans l'URL de l'iframe), état d'origine des deux réglages.

| # | Rendu du contrôle | Message exact | Emplacement | Moment | Au clic |
|---|---|---|---|---|---|

Pour la liste B, une ligne par état de la gestion des erreurs, avec la valeur de `lblB`.

Puis une rubrique **Hors périmètre**, une ligne par remarque.

Règles : rien de supposé (« non vu » si on ne l'a pas vu), citations exactes et en français, aucun identifiant de tenant, d'environnement ou d'app.

## État final

Réglages remis dans leur état d'origine, app enregistrée. L'écran `scrMobile` est gardé.

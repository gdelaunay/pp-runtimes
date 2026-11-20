# Fiche de relevé : valeurs par défaut de cinq contrôles modernes

**But** : la formule par défaut de chaque propriété d'entrée de cinq contrôles, telle que Studio la pose quand on insère le contrôle par le volet. Rien d'autre.

**Interdits** :
- ne relever ni les sorties, ni le rendu, ni le comportement ;
- ne relever aucun autre contrôle que ceux de la liste ;
- ne modifier aucun fichier du dépôt ;
- ne créer ni app, ni table, ni connexion.

Hors de la liste, une remarque tient en une ligne dans « Hors périmètre », sans la creuser.

## Lieu

- Environnement **Développement**, app canvas « Relevés parité » (bac à sable, modifiable).
- Créer un écran dédié `scrDefauts`.
- « Contrôles et thèmes modernes » doit être activé (Paramètres > Mises à jour > Nouveau). Noter son état d'origine.
- Méthode Studio : [.releves/studio.md](.releves/studio.md).

## Méthode

Pour chaque contrôle, dans l'ordre :

1. L'insérer sur `scrDefauts` **par le volet Insérer**, sous son libellé, sans rien configurer.
2. Clic droit sur le contrôle dans l'arborescence, puis « Afficher le code ». Copier le YAML tel quel : ce sont les valeurs que Studio pose à l'insertion.
3. Volet Propriétés, onglet **Avancé** : pour chaque propriété d'entrée de la liste, recopier la formule exacte affichée. Une propriété vide s'écrit « vide », une propriété absente de l'onglet « absente ».
4. Si le contrôle contient des enfants (modèle de galerie, colonnes), faire de même pour chacun, avec son type et son nom.

## Liste fermée

| # | Libellé du volet | Catégorie du volet | Type | Propriétés d'entrée attendues |
|---|---|---|---|---|
| 1 | Galerie de cartes | Disposition | `ModernCardGallery` | 54 |
| 2 | Table | Disposition | `Table` | 31 |
| 3 | Carte de mesures | Affichage | `ModernMetricCard` | 41 |
| 4 | Groupe d'avatars | Affichage | `ModernAvatarGroup` | 40 |
| 5 | Persona | Affichage | `ModernPersona` | 48 |

Les noms des propriétés d'entrée sont dans `canvas/reference/controls.json` (lecture seule) : champ `inputs` de l'entrée du même `name`. Relever exactement ces propriétés ; une propriété de l'onglet Avancé qui n'y est pas va dans « Hors périmètre ».

Déjà relevé, à ne pas refaire : type et version de chaque contrôle (`version` dans `controls.json`).

## Cas limites

- Si l'insertion demande une source de données, choisir la table Dataverse « Projets pp ». Si la source est facultative, n'en choisir aucune. Noter le choix fait.
- Si une entrée insère plusieurs contrôles, relever chacun, avec son type.
- Si une entrée est absente du volet, noter le message exact et passer.

## Livrable

Rapport `RAPPORT-DEFAUTS.md` à la racine. En tête : date, version de Studio (`/v3.xxxxx/` dans l'URL de l'iframe), état d'origine de « Contrôles et thèmes modernes », source choisie à l'insertion.

Une section par contrôle, avec :
- le YAML de « Afficher le code » ;
- un tableau, une ligne par propriété d'entrée de `controls.json`.

| Propriété | Formule par défaut |
|---|---|

Puis une rubrique **Hors périmètre**, une ligne par remarque.

Règles : rien de supposé (« non vu » si on ne l'a pas vu), formules recopiées à l'identique, aucun identifiant de tenant, d'environnement ou d'app.

## État final

Réglage remis dans son état d'origine, app enregistrée. L'écran `scrDefauts` est gardé.

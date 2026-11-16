# Données initiales

`serve … --data <dossier>` : lignes chargées si la base est vide (aucune ligne dans aucune table), au format de `pp data` (`docs/fr/data.md` de pp-toolkit). Code : `Seed.cs`. [Retour](database.md)

## Fichiers

`<dossier>/*.yaml`, `*.yml`, `*.csv`, un fichier par table ; ceux qui commencent par `_` sont ignorés.

```yaml
Table: pptst_ppprojet          # facultatif : nom du fichier par défaut
Records:
  - Id: 0f8c…                  # facultatif : clé primaire
    Nom: Alpha
    Statut: Actif              # choix : libellé ou valeur
    Tags: [A, C]               # choix multiple
    DateDebut: 2026-11-01
    Client: Contoso            # lookup : nom principal de la ligne visée
    ManyToMany:                # associations N-N, par relation
      contact: [{ emailaddress1: anne@contoso.fr }]
```

CSV : format de l'import et de l'export du maker. Table = nom du fichier ; en-tête = noms des colonnes ; `<table>id` : clé primaire ; séparateur `,` ou `;` (détecté sur l'en-tête) ; cellules entre guillemets ou non ; UTF-8 avec ou sans BOM ; cellule vide : colonne absente, `null` : vide ; choix multiple séparé par `;`.

## Noms

- Table : nom logique, nom de schéma (avec ou sans préfixe d'éditeur), jeu d'entités ou nom d'affichage (casse ignorée).
- Colonne : nom logique, nom de schéma ou d'affichage, avec ou sans préfixe ; lookup aussi par sa propriété de navigation.

## Valeurs

| Colonne | Valeur |
|---|---|
| texte, GUID, date, date et heure | texte (date et heure sans fuseau : UTC ; format de l'export accepté) |
| nombre | nombre (virgule décimale acceptée) |
| booléen | `true` / `false`, ou libellé de l'option |
| choix | libellé (casse ignorée) ou valeur |
| choix multiple | liste YAML, ou `;` en CSV |
| lookup | GUID, nom principal de la ligne visée, ou `{ colonne: valeur }` |

Lookups résolus parmi les lignes des fichiers, une fois tout lu (cible dans un autre fichier ou plus loin) ; table visée hors du schéma : GUID seulement, gardé tel quel. Colonnes non modifiables d'un export (`createdon`, `versionnumber`…) et colonnes calculées : ignorées. `Key` (identification de `pp data push`) : sans objet.

`ManyToMany` (YAML) : relation désignée par son nom de schéma (avec ou sans préfixe) ou par la table de l'autre côté (s'il n'y a qu'une relation vers elle) ; lignes associées désignées comme un lookup, parmi les données lues.

Les lignes sont écrites comme une création par la Web API ([api](api.md#écritures) : colonnes système, état, booléens par défaut), vérifiées pareil (longueur, bornes, options).

## Erreurs

Toutes relevées avant toute écriture, avec fichier et ligne : table ou colonne inconnue, valeur invalide, choix inconnu, lookup ou association sans ligne ou ambigu, relation N-N inconnue ou ambiguë, clé qui n'est pas un GUID. Le service ne démarre pas (code 2).

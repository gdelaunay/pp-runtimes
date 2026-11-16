# Fiche langue anglaise — relevés au player

Fiche de travail pour un relevé **sans contexte du dépôt**. Objet : obtenir, sur un player en anglais, chaque texte que Power Apps affiche et que le runtime local reproduit aujourd'hui en français, et établir ce qui décide de la langue. Rien ne se déduit de la doc : chaque réponse vient d'une mesure, sinon « non établi ».

Côté runtime (pour situer) : l'évaluation suit déjà la locale du navigateur (`Language()`, `Text`, `Value`, `Calendar.*`, nombres et dates convertis en texte) ; restent en français les textes ci-dessous. Les réponses alimentent `canvas/docs/fr/support.md` et la traduction des textes du front et du moteur.

## Terrains

1. **Player publié** — la référence. L'app « Relevés » (environnement de dev gd-dev, `https://dev-gd.crm12.dynamics.com`), publiée, ouverte par son lien de lecture.
2. **Studio** (aperçu) — seulement pour la question A3 et les écarts éventuels au player.

Passer en anglais, **en notant ce qui a été changé** (question A) :

- **Navigateur** : Chrome → Paramètres → Langues → anglais (États-Unis) en tête, puis relancer ; ou un profil Chrome neuf lancé avec `--lang=en-US`. Vérifier `navigator.language` dans la console.
- **Compte Power Apps** : make.powerapps.com → engrenage → Paramètres → langue (redirige vers les réglages Microsoft 365, « Langue et région »).
- **Dataverse** : Options personnelles de l'utilisateur (Paramètres avancés → Personnaliser → Langues → langue de l'interface utilisateur), si un module linguistique anglais est installé ; sinon le noter.

## L'app de relevé

Un écran `LangueEN` dans l'app « Relevés », collé en YAML (clic droit sur le canevas, Échap, clic, Ctrl+V). La table `Projets pp` (Dataverse, gd-dev) doit être ajoutée à l'app si elle n'y est pas. Après le collage :

- **`frmNom`** : DataSource `'Projets pp'`, `DefaultMode` = `FormMode.New`, ajouter le champ **Nom** par le volet des champs (Studio génère la carte).
- Laisser les autres contrôles tels quels ; publier.

```yaml
- LangueEN:
    Control: Screen
    Children:
      - lblLang:
          Control: Label
          Properties:
            Text: ="Language=" & Language()
            Y: =0
            Width: =640
      - lblNombre:
          Control: Label
          Properties:
            Text: =1234.5
            Y: =40
      - lblDate:
          Control: Label
          Properties:
            Text: =Date(2026, 1, 1)
            Y: =80
      - lblDateHeure:
          Control: Label
          Properties:
            Text: =DateTime(2026, 1, 1, 8, 30, 0)
            Y: =120
            Width: =640
      - lblDateHeurePM:
          Control: Label
          Properties:
            Text: =DateTime(2026, 1, 1, 14, 5, 0)
            Y: =160
            Width: =640
      - lblMois:
          Control: Label
          Properties:
            Text: =Concat(Calendar.MonthsLong(), Value, ",")
            Y: =200
            Width: =1200
      - lblErr:
          Control: Label
          Properties:
            Text: ="Err=" & vErr
            Y: =240
            Width: =1300
            Height: =80
      - btnRequis:
          Control: Classic/Button
          Properties:
            Text: ="Requis"
            OnSelect: |-
              =IfError(Patch('Projets pp', Defaults('Projets pp'), {Nom: ""}), Set(vErr, FirstError.Message))
            X: =0
            Y: =330
      - btnLongueur:
          Control: Classic/Button
          Properties:
            Text: ="Longueur"
            OnSelect: |-
              =IfError(Patch('Projets pp', Defaults('Projets pp'), {Nom: "relevé EN", 'Référence': Left(Concat(Sequence(60), "x"), 51)}), Set(vErr, FirstError.Message))
            X: =170
            Y: =330
      - btnBornes:
          Control: Classic/Button
          Properties:
            Text: ="Bornes"
            OnSelect: |-
              =IfError(Patch('Projets pp', Defaults('Projets pp'), {Nom: "relevé EN", 'Priorité': 25}), Set(vErr, FirstError.Message))
            X: =340
            Y: =330
      - btnIntrouvable:
          Control: Classic/Button
          Properties:
            Text: ="Introuvable"
            OnSelect: |-
              =Set(vRec, Patch('Projets pp', Defaults('Projets pp'), {Nom: "relevé EN temporaire"})); Remove('Projets pp', vRec); IfError(Remove('Projets pp', vRec), Set(vErr, FirstError.Message))
            X: =510
            Y: =330
      - btnMiseAJour:
          Control: Classic/Button
          Properties:
            Text: ="Update"
            OnSelect: |-
              =IfError(Update('Projets pp', First('Projets pp'), {Nom: "relevé EN"}), Set(vErr, FirstError.Message))
            X: =680
            Y: =330
      - dtSansDonnees:
          Control: DataTable
          Properties:
            X: =0
            Y: =400
            Width: =400
            Height: =120
      - dtVide:
          Control: DataTable
          Properties:
            Items: =Filter('Projets pp', Nom = "aucune ligne ne porte ce nom")
            X: =420
            Y: =400
            Width: =400
            Height: =120
      - frmSansItem:
          Control: Form
          Properties:
            DataSource: ='Projets pp'
            X: =840
            Y: =400
            Width: =400
            Height: =120
      - frmChargement:
          Control: Form
          Properties:
            DataSource: ='Projets pp'
            Item: =Blank()
            X: =0
            Y: =540
            Width: =400
            Height: =120
      - frmNom:
          Control: Form
          Properties:
            DataSource: ='Projets pp'
            DefaultMode: =FormMode.New
            X: =420
            Y: =540
            Width: =400
            Height: =200
      - btnSoumettre:
          Control: Classic/Button
          Properties:
            Text: ="Soumettre"
            OnSelect: =SubmitForm(frmNom)
            X: =840
            Y: =540
      - lblFormErr:
          Control: Label
          Properties:
            Text: ="FormErr=" & frmNom.Error
            X: =840
            Y: =600
            Width: =500
            Height: =120
      - cmbA:
          Control: Classic/ComboBox
          Properties:
            Items: =["un", "deux"]
            X: =0
            Y: =760
      - dpA:
          Control: Classic/DatePicker
          Properties:
            DefaultDate: =Date(2026, 11, 12)
            X: =360
            Y: =760
      - dpVide:
          Control: Classic/DatePicker
          Properties:
            DefaultDate: =Blank()
            X: =720
            Y: =760
      - attA:
          Control: Attachments
          Properties:
            X: =0
            Y: =820
            Width: =400
            Height: =120
      - galA:
          Control: Gallery
          Variant: Vertical
          Properties:
            Items: =Sequence(30)
            ShowNavigation: =true
            X: =420
            Y: =820
            Width: =300
            Height: =200
          Children:
            - lblLigne:
                Control: Label
                Properties:
                  Text: =ThisItem.Value
      - gridA:
          Control: ModernDataGrid
          Properties:
            Items: ='Projets pp'
            X: =740
            Y: =820
            Width: =600
            Height: =200
```

Si une ligne « relevé EN… » reste dans `Projets pp` après les essais, la supprimer.

## Questions

Pour chaque réponse : le texte **exact** (copié du DOM, pas recopié à l'œil), le terrain, et la capture si la mise en page change (texte plus long, retour à la ligne). Le DOM du player est dans une iframe : DevTools → choisir la cible en haut de la console, ou clic droit → Inspecter. Les messages d'erreur se lisent dans `lblErr` / `lblFormErr` et dans le bandeau de notification du player.

### A. Ce qui décide de la langue

| # | Question |
|---|---|
| A1 | Navigateur seul en anglais (compte et Dataverse en français) : que deviennent `lblLang`, `lblNombre`, `lblDate`, les textes des contrôles (B) et les messages (C) ? |
| A2 | Compte Power Apps seul en anglais (navigateur en français) : mêmes points. |
| A3 | Studio : sa langue d'interface suit-elle le navigateur ou le compte ? L'aperçu de Studio et le player publié donnent-ils les mêmes textes ? |
| A4 | Messages Dataverse (C1 à C4) : suivent-ils la langue du player ou celle de l'utilisateur Dataverse ? Si aucun module anglais n'est installé dans gd-dev, le noter. |
| A5 | Langue du navigateur ni française ni anglaise (allemand, `de-DE`) : `lblLang`, `lblNombre`, `lblDate`, `lblDateHeure` et un texte de contrôle (B1). |

### B. Textes des contrôles (en anglais, puis en français pour confirmer la référence)

| # | Contrôle | Texte français actuel |
|---|---|---|
| B1 | `dtVide` | « Aucun élément à afficher » |
| B2 | `dtSansDonnees` | « Cette table n’est connectée à aucunes données » |
| B3 | `frmSansItem` | « Aucun élément à afficher » |
| B4 | `frmChargement` | « Obtention de vos données… » |
| B5 | `cmbA`, sans choix | invite « Rechercher des éléments » |
| B6 | `dpA` | nom accessible « 12/11/2026. Ouvrir le calendrier pour sélectionner une date » ; champ « 12 novembre 2026 » (format `ShortDate`) ; calendrier ouvert : boutons « OK », « Annuler », « Mois précédent » (et suivant), liste « Année » ; aria-labels des jours |
| B7 | `dpVide` | invite grise « 31 décembre 2001 » |
| B8 | `attA` | texte d'un fichier ajouté non enregistré : « Non enregistré » ; autres textes du contrôle (invite de dépôt, « Joindre un fichier »…) |
| B9 | `galA` | nom accessible de la liste « Galerie » ; ligne « Élément 3 », ligne choisie « Élément 3. Sélectionné. » ; boutons de navigation « Afficher les éléments suivants », « Afficher les éléments précédents » |
| B10 | `gridA` | invite de recherche « Rechercher » ; case d'en-tête « Sélectionner toutes les lignes » |

### C. Messages lus par l'app

| # | Déclencheur | Texte français actuel |
|---|---|---|
| C1 | `btnRequis` | « Le champ « pptst_nom » est obligatoire. » |
| C2 | `btnLongueur` | « La longueur doit être comprise entre 0 et 50 » |
| C3 | `btnBornes` | « La valeur doit être de 0 à 20 » (et le séparateur des milliers sur une borne ≥ 1000 si un cas se présente) |
| C4 | `btnMiseAJour` | « La colonne « pptst_ppprojetid » est générée par le serveur et ne peut pas être spécifiée. » |
| C5 | `btnIntrouvable` | `lblErr` : « L'enregistrement spécifié est introuvable. » ; bandeau : « Erreur réseau lors de l'utilisation de la fonction Remove : L'enregistrement spécifié est introuvable. Réponse du serveur : … » |
| C6 | `btnSoumettre`, Nom vide | carte : « Nom est obligatoire. » ; `lblFormErr` : « Une entrée est obligatoire ou la valeur d'une entrée n'est pas valide. Champ(s) présentant des problèmes : « Nom ». Veuillez la corriger et réessayer. » |
| C7 | tout échec d'écriture notifié | préfixe du bandeau « Erreur réseau lors de l'utilisation de la fonction <Fonction> : » |

### D. Valeurs converties (contrôle de la partie déjà faite)

| # | Contrôle | Attendu côté runtime en anglais (en-US) |
|---|---|---|
| D1 | `lblLang` | `Language=en-US` |
| D2 | `lblNombre` | `1234.5` |
| D3 | `lblDate` | `1/1/2026` |
| D4 | `lblDateHeure`, `lblDateHeurePM` | supposé `1/1/2026 8:30 AM` et `1/1/2026 2:05 PM` — à relever (en français : « 1 janvier 2026 8:30 ») |
| D5 | `lblMois` | `January,February,…` |

## Rapport

Un fichier `rapport-langue-anglais.md` à la racine : une section par question, verdict net puis preuve (extrait DOM, valeur copiée, capture), terrain et date. Les écarts entre Studio et le player sont signalés à part.

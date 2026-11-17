# Rapport langue — player et Studio en anglais, français et allemand

Objet : les textes que Power Apps affiche selon la langue (valeurs converties, textes des contrôles, messages d'erreur) et ce qui décide de cette langue. Les noms accessibles et attributs, lisibles seulement dans le DOM de l'iframe du player, sont renvoyés à [fiche-langue-dom.md](fiche-langue-dom.md).

Terrain : app « Relevés », environnement « Développement » (gd-dev), table Dataverse `Projets pp` (`pptst_PpProjet`), player publié et Studio, Chrome sous Windows, compte `dev@…`, 2026-11-17. Langue du compte : My Account → Paramètres & confidentialité → Langue d'affichage ; après chaque changement, déconnexion et reconnexion.

Écrans de relevé (format Studio `Screens:`, fixe 1366 × 768), ouverts par `?ecran=LangueEN` ou `?ecran=LangueEN2` (`App.StartScreen`) :

- `LangueEN` : labels `lblLang` (`"Language=" & Language()`), `lblNombre` (`1234.5`), `lblDate` (`Date(2026, 1, 1)`), `lblDateHeure` (`DateTime(2026, 1, 1, 8, 30, 0)`), `lblDateHeurePM` (`14:05`), `lblMois` (`Concat(Calendar.MonthsLong(), Value, ",")`) ; boutons qui posent `FirstError.Message` dans `vErr` : Requis (`Patch` avec `Nom: ""`), Longueur (`'Référence'` de 51 caractères, maximum 50), Bornes (`'Priorité': 25`, de 0 à 20), Introuvable (second `Remove` d'une ligne supprimée), Update (`Update('Projets pp', First('Projets pp'), {Nom: …})`) ; DataTable sans `Items` et filtrée sur rien, `Form` sans `Item`, avec `Item: Blank()`, et `frmNom` (mode `New`, champ Nom, `SubmitForm`).
- `LangueEN2` : `Classic/ComboBox`, `Classic/DatePicker` (12/11/2026 et vide), `Attachments`, galerie de `Sequence(30)` avec navigation, `ModernDataGrid`.

Valeurs copiées par un bouton `Copy(…)` puis lues dans le presse-papiers ; textes des contrôles lus sur capture (marqués « capture »).

## Passes

| Passe | Navigateur (`navigator.language`) | Langue du compte | Player | Studio |
|---|---|---|---|---|
| 1 | `en-US` | aucune préférence | anglais | anglais |
| 2 | `fr` | English (United States) | anglais | français |
| 3 | `fr` | French (France) | français | — |
| 4 | `de` | French (France) | français | allemand |
| 5 | `de` | Deutsch | allemand (un chargement sur trois en français, propagation) | — |

## A. Ce qui décide de la langue

**A1 — Navigateur seul en anglais : tout le player en anglais.** Compte sans préférence (« No Preference Set [English (United States)] ») : le player suit le navigateur.

**A2 — Compte seul en anglais : tout le player en anglais.** Navigateur en `fr`, compte en anglais : `Language=en-US`, textes et messages identiques à A1. **Le player suit la langue du compte** ; le navigateur ne compte que si le compte n'en a pas.

**A3 — Studio suit le navigateur, pas le compte ; l'aperçu diffère du player.** Passe 2 : interface de Studio en français, séparateur `;`, canevas et aperçu à la locale du navigateur (`Language=fr`, « 1 janvier 2026 8:30 », « 14:05 », DatePicker « 12 novembre 2026 », calendrier « OK / Annuler ») alors que le player publié est en anglais. Passe 4 : Studio en allemand (`Language=de`, `01.01.2026 08:30`, « Diese Datentabelle wurde noch nicht mit Daten verbunden. »), player en français. Le portail make.powerapps.com suit aussi le navigateur.

**A4 — Messages Dataverse : la partie Power Apps suit le player, la réponse du serveur reste en anglais.** C5 dans les trois langues : `Entity 'pptst_PpProjet' With Id = … Does Not Exist` ne change pas ; seul l'habillage (« Server Response: », « Réponse du serveur : », « Serverantwort: ») est traduit. Les messages de validation (C2, C3, C4) sont produits avant l'envoi, dans la langue du player.

**A5 — Une troisième langue est servie par le compte, pas par le navigateur.** Navigateur `de` et compte français : player en français. Compte en allemand : player en allemand (`Language=de`, `01.01.2026 08:30`, `Januar…Dezember`, « Keine anzuzeigenden Elemente », « Ihre Daten werden abgerufen… », messages « Netzwerkfehler bei Verwendung der Patch-Funktion: … », calendrier « Donnerstag », « Son Mon Die Mit Don Fre Sam », « OK », « Abbrechen »). Juste après le changement de compte, un chargement sur trois est revenu en français (propagation).

Le runtime ne garde que deux locales, français si la langue est le français, anglais pour toute autre : l'allemand n'est relevé que pour établir ce comportement, ses messages C3, C4 et C6 sont sans objet.

## B. Textes des contrôles

Player, capture. « — » : même texte qu'en anglais.

| # | Contrôle | Anglais | Français | Allemand |
|---|---|---|---|---|
| B1 | DataTable filtrée sur rien | « No items to display » | « Aucun élément à afficher » | « Keine anzuzeigenden Elemente » |
| B2 | DataTable sans `Items` | « This table isn't connected to any data » | « Cette table n'est connectée à aucunes données » (tronqué à l'écran, centré) | « … Tabelle wurde noch nicht mit Daten verk… » (tronqué) |
| B3 | `Form` sans `Item` | « Getting your data ... » | « Obtention de vos données… » | « Ihre Daten werden abgerufen… » |
| B4 | `Form`, `Item: Blank()` | « Getting your data ... » | « Obtention de vos données… » | « Ihre Daten werden abgerufen… » |
| B5 | `Classic/ComboBox` | « Find items » | — | — |
| B6 | `Classic/DatePicker`, 12/11/2026 | champ « 11/12/2026 » ; calendrier « Thursday », « November 2026 », « Sun Mon Tue Wed Thu Fri Sat », « Ok », « Cancel » | « 12 novembre 2026 » ; « jeudi », « novembre 2026 », « dim lun mar mer jeu ven sam », « OK », « Annuler » | « 12.11.2026 » ; « Donnerstag », « November 2026 », « Son Mon Die Mit Don Fre Sam », « OK », « Abbrechen » |
| B7 | `Classic/DatePicker` vide | « 12/31/2001 » | « 31 décembre 2001 » | « 31.12.2001 » |
| B8 | `Attachments` vide | « There is nothing attached. », « Attach file » | — | — |
| B9 | galerie | bouton de navigation : chevron sans texte | — | — |
| B10 | `ModernDataGrid` | case d'en-tête sans texte | — | — |

- B3 et B4 affichent le même texte : un `Form` sans `Item` reste en chargement, il n'affiche pas « Aucun élément à afficher ».
- B5 et B8 sont en anglais dans toutes les passes, player et Studio, y compris après un rechargement complet : textes non traduits par Power Apps.
- Le calendrier commence le dimanche dans les trois langues.
- Anglais : « Ok » (k minuscule) ; français et allemand : « OK ».
- Le bandeau « This app is in a Developer environment. This is for development and test purposes only. » reste en anglais dans toutes les langues ; le reste de l'en-tête du player suit (« Share », « Partager », « Freigeben »).
- Noms accessibles (B6, B9, B10), texte d'un fichier joint non enregistré (B8), « ... » ou « … » : [fiche-langue-dom.md](fiche-langue-dom.md).

## C. Messages lus par l'app

`FirstError.Message`, copié. Apostrophes typographiques (U+2019) en français.

| # | Déclencheur | Anglais | Français | Allemand |
|---|---|---|---|---|
| C1 | Requis | aucune erreur : le `Patch` avec `Nom: ""` passe | aucune erreur | — |
| C2 | Longueur | `Network error when using Patch function: [Projets pp] Length must be between 0 and 50` | `Erreur réseau lors de l’utilisation de la fonction Patch : [Projets pp] La longueur doit être comprise entre 0 et 50` | `Netzwerkfehler bei Verwendung der Patch-Funktion: [Projets pp] Die Länge muss zwischen 0 und 50 liegen` |
| C3 | Bornes | `Network error when using Patch function: [Projets pp] Value must be between 0 and 20` | `Erreur réseau lors de l’utilisation de la fonction Patch : [Projets pp] La valeur doit être de 0 à 20` | non relevé |
| C4 | Update | `Network error when using Update function: [Projets pp] Field '_ownerid_value' is required.` | `Erreur réseau lors de l’utilisation de la fonction Update : [Projets pp] Le champ « _ownerid_value » est obligatoire.` | non relevé |
| C5 | Introuvable | `Network error when using Remove function: The specified record was not found.` + saut de ligne + `Server Response: [Projets pp] Entity 'pptst_PpProjet' With Id = <id> Does Not Exist` | `Erreur réseau lors de l’utilisation de la fonction Remove : L’enregistrement spécifié est introuvable.` + `Réponse du serveur : [Projets pp] Entity 'pptst_PpProjet' With Id = <id> Does Not Exist` | `Netzwerkfehler bei Verwendung der Remove-Funktion: Der angegebene Datensatz wurde nicht gefunden.` + `Serverantwort: [Projets pp] Entity 'pptst_PpProjet' With Id = <id> Does Not Exist` |
| C6 | `SubmitForm`, Nom vide | `frmNom.Error` et bandeau : `An entry is required or has an invalid value. Field(s) with problems: 'Nom'. Please correct and try again.` ; carte « Nom is required… » (tronqué) | `Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Nom ». Veuillez la corriger et réessayer.` ; carte « Nom est obligatoire… » (tronqué) | non relevé |
| C7 | préfixe | `Network error when using <Fonction> function: ` | `Erreur réseau lors de l’utilisation de la fonction <Fonction> : ` | `Netzwerkfehler bei Verwendung der <Fonction>-Funktion: ` |

- C1 : Dataverse accepte un nom vide par `Patch` ; seul le formulaire l'exige (C6).
- C4 : `Update` remplace toute la ligne ; l'erreur porte sur le propriétaire, pas sur la colonne clé.
- Le préfixe C7 fait partie de `FirstError.Message`.

## D. Valeurs converties

`lblLang` … `lblMois`, copiés (`.Text`), player.

| # | Anglais | Français | Allemand |
|---|---|---|---|
| D1 | `Language=en-US` | `Language=fr` | `Language=de` |
| D2 | `1234.5` | `1234,5` | `1234,5` |
| D3 | `1/1/2026` | `1 janvier 2026` | `01.01.2026` |
| D4 | `1/1/2026 8:30 AM`, `1/1/2026 2:05 PM` | `1 janvier 2026 8:30`, `1 janvier 2026 14:05` | `01.01.2026 08:30`, `01.01.2026 14:05` |
| D5 | `January,February,…,December` | `janvier,février,…,décembre` | `Januar,Februar,März,…,Dezember` |

- `Language()` rend la langue seule (`fr`, `de`) hors anglais, `en-US` en anglais.
- D2 : la valeur lue en formule suit la langue, mais le label **affiche** `1234.5` en français comme en allemand (capture, player et Studio) : à confirmer dans le DOM ([fiche-langue-dom.md](fiche-langue-dom.md), D11).

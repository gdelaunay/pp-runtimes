# Rapport de relevés — manques de parité (passe rapide)

- Date : 18/11/2026.
- Environnement : gd-dev (`https://dev-gd.crm12.dynamics.com`), app « Relevés » (solution du bac à sable), player publié `apps.powerapps.com/play/e/a6b6cf02-…/a/4721817e-…`.
- Conditions : tablette 1366×768, Studio et player en fr-FR, thème Power Apps, Chrome. Utilisateur courant : « # dev » (`dev@…`).
- Lecture : bouton `Copy(…)` au player puis `Get-Clipboard` ; bandeaux `Notify` lus par JS dans la page hôte (ils n'y sont pas dans l'iframe) ; vérifications Dataverse par l'API Web (`/api/data/v9.2/…`) dans le navigateur.
- Studio : la barre de formule suit la langue (fr-FR : `;` entre arguments, `;;` entre actions) ; le YAML collé reste en syntaxe en-US.

Verdicts : ✅ hypothèse confirmée, ❌ contredite, ➕ nouveau, ⛔ non relevé.

## 1. Fonctions, formulaires, données

Écran `scrR1`. Formulaire `frm` (`Form`, `DataSource: 'Projets pp'`, `Item: First('Projets pp')`, `DefaultMode: FormMode.New`), cartes `Nom_DataCard1` (`pptst_nom`, requis) et `Priorité_DataCard1` (`pptst_priorite`, plage 0 à 20). Label témoin : `frm.Error`, `Text(frm.ErrorKind)`, `frm.Valid`, `Text(frm.Mode)`, `frm.Unsaved`, `Error`/`Valid` des deux cartes.

### 1.1 `Notify`

Le bandeau est rendu par la **page hôte** du player (`apps.powerapps.com`), pas dans l'iframe de l'app : Fluent UI `MessageBar` (`div.ms-MessageBar`, `role="region"`, texte dans `.ms-MessageBar-text` avec `aria-live="assertive"`, bouton `aria-label="Fermer"`, `title="Fermer"`). Suivi par un `MutationObserver` horodaté.

| Appel | Observé |
|---|---|
| `Notify("texte")` | bandeau info ; apparu à +0,12 s, retiré à +10,0 s |
| `Notify(…, NotificationType.Error)` | bandeau erreur ; retiré à +10,0 s |
| `Notify(…, NotificationType.Warning)` | bandeau avertissement ; retiré à +10,0 s |
| `Notify(…, NotificationType.Success)` | bandeau succès ; retiré à +10,0 s |
| `Notify("t", NotificationType.Information, 2000)` | retiré à +2,0 s |
| `Notify("un"); Notify("deux", NotificationType.Error)` | deux bandeaux empilés, le premier appel en haut, le second dessous ; chacun retiré 10 s après son propre appel |
| deux clics sur `Notify("texte")` à 1 s d'écart | deux bandeaux identiques empilés (pas de dédoublonnage) |
| clic sur « Fermer » | le bandeau disparaît aussitôt, les autres remontent |
| `SubmitForm` en échec | le player pose lui-même un bandeau erreur avec `frm.Error` |

Position : pleine largeur de la fenêtre (1318 px), sous la barre de titre du player (`top` 48 px), 32 px de haut chacun, empilés vers le bas (48, 80, 112…). Les bandeaux **recouvrent** l'app : l'iframe ne bouge pas (`top` 48, hauteur 818 avant, pendant et après).

Look (texte 12 px Segoe UI, `rgb(50, 49, 48)`) :

| Type | Classe | Fond | Icône (`data-icon-name`) | Couleur d'icône |
|---|---|---|---|---|
| Information (défaut) | `ms-MessageBar` | `rgb(243, 242, 241)` | `Info` | — |
| Error | `ms-MessageBar--error` | `rgb(253, 231, 233)` | `ErrorBadge` | `rgb(168, 0, 0)` |
| Warning | `ms-MessageBar--warning` | `rgb(255, 244, 206)` | `Info` | `rgb(121, 119, 117)` |
| Success | `ms-MessageBar--success` | `rgb(223, 246, 221)` | `Completed` | `rgb(16, 124, 16)` |

Toutes ont aussi `ms-MessageBar-multiline`. Verdict : ➕ (rien dans le front aujourd'hui).

### 1.2 `Validate`, ordre en forme record

`Validate('Projets pp', Defaults('Projets pp'), …)` avec `pptst_priorite` à 99 (hors plage) et `pptst_nom` vide (requis) :

| Forme | Résultat |
|---|---|
| littéral `{pptst_priorite: 99, pptst_nom: Blank()}` | `La valeur doit être de 0 à 20` |
| variable `Set(v, {pptst_priorite: 99, pptst_nom: Blank()})` | `La valeur doit être de 0 à 20` |
| formule `If(true, {pptst_priorite: 99, pptst_nom: Blank()})` | `La valeur doit être de 0 à 20` |
| littéral inversé `{pptst_nom: Blank(), pptst_priorite: 99}` | `Le champ « pptst_nom » est obligatoire.` |
| variable inversée `Set(v2, {pptst_nom: Blank(), pptst_priorite: 99})` | `Le champ « pptst_nom » est obligatoire.` |
| `{pptst_nom: Blank()}` seul | `Le champ « pptst_nom » est obligatoire.` |

Verdict : ❌. Studio rend l'erreur du **premier champ du record dans l'ordre d'écriture**, que ce soit un littéral, une variable ou une formule, et non l'ordre des noms logiques. Le texte du requis est confirmé : `Le champ « pptst_nom » est obligatoire.` (nom logique).

### 1.3 `NewForm` / `ViewForm` après une erreur

Mode `New`, Nom vide, `SubmitForm(frm)` :
- `frm.Error` = `Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Nom ». Veuillez la corriger et réessayer.`
- `ErrorKind` = 11, `Valid` = false, `Mode` = 1 ;
- `Nom_DataCard1.Error` = `Nom est obligatoire.`, `Valid` false.

Avant toute soumission, en mode New : `Error` vide, `ErrorKind` 0, `Valid` false (Nom requis vide), `Nom_DataCard1.Error` vide.

| Action ensuite | `frm.Error` | `ErrorKind` | `Valid` | `Mode` | `Unsaved` | `Nom_DataCard1.Error` |
|---|---|---|---|---|---|---|
| `NewForm(frm)` (déjà en New) | gardée | 11 | false | 1 | true | `Nom est obligatoire.` |
| `ViewForm(frm)` | gardée | 11 | true | 2 | false | vide |
| `NewForm(frm)` (depuis View) | gardée | 11 | false | 1 | true | `Nom est obligatoire.` (revient) |
| `EditForm(frm)` | gardée | 11 | true | 0 | false | vide |
| `ResetForm(frm)` | **vide** | **0** | false | **1** (retour à `DefaultMode`) | true | vide |

Verdict : ✅. `NewForm` et `ViewForm` gardent `frm.Error` et `ErrorKind`, comme `EditForm`. ➕ L'erreur de la carte requise revient à chaque `NewForm` après une soumission en échec. `ResetForm` efface l'erreur et repasse au mode par défaut.

### 1.4 `Valid` avec une valeur hors contrainte

`EditForm(frm)` sur la première ligne, saisie de `99` dans Priorité puis Tab :
- `Priorité_DataCard1.Error` = `La valeur doit être de 0 à 20`, `Priorité_DataCard1.Valid` = false, affiché sous le champ (bordure rouge) ;
- **`frm.Valid` = false**, `Unsaved` true, `frm.Error` inchangé.

Puis `SubmitForm(frm)` : refusé côté client. `frm.Error` = `Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Priorité ». Veuillez la corriger et réessayer.`, `ErrorKind` 11, et un bandeau erreur au même texte.

Verdict : ❌. L'erreur de carte est bien là, mais `frm.Valid` passe à false (l'hypothèse disait vrai).

### 1.5 `Patch` upsert, propriétaire

1. `Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "R15", Owner: LookUp(Users, internalemailaddress = "test@…")})` : ligne créée, propriétaire « # test ».
2. `Set(snap, LookUp(…))` : la ligne est gardée en variable (`snap.Owner` = « # test »).
3. `Remove('Projets pp', snap)` : la ligne n'existe plus.
4. `Patch('Projets pp', snap, {pptst_nom: "R15 bis"})` : aucune erreur, la ligne est recréée avec sa clé.

Propriétaire de la ligne recréée : **« # dev », l'utilisateur courant**. Lu dans l'app (`AsType(LookUp(…).Owner, Users).fullname`) et vérifié par l'API Web : `_ownerid_value` = `_createdby_value` = id de « # dev », `createdon` = `modifiedon`. Le propriétaire d'origine (`snap.Owner`, « # test ») n'est pas repris.

Verdict : ➕ (le point était non relevé). L'upsert ne renvoie pas le propriétaire de la ligne d'origine : Dataverse affecte l'appelant.

### 1.6 Collection, `MinValue`/`MaxValue`

`ClearCollect(c, 'Projets pp')` (305 lignes), puis :

| Écriture | Résultat |
|---|---|
| `Patch(c, First(c), {pptst_priorite: 99})` | pas d'erreur, `First(c).pptst_priorite` = 99, `Errors(c)` vide |
| `Collect(c, {pptst_nom: "x", pptst_priorite: 99})` | pas d'erreur, 306 lignes, dernière à 99, `Errors(c)` vide |

Verdict : ✅. Une collection copiée d'une table Dataverse ne vérifie pas la plage de la colonne.

## 2. Clavier et listes des classiques

Écran `scrR2`, `Items` = `["Un", …, "Dix"]`, compteurs `Set(n, n + 1)` dans `OnChange`, label témoin. Clavier : vraies touches (événements de confiance) au player.

Piège Studio : une `Classic/ComboBox` collée dans un YAML d'écran (`Screens:`) garde au player ses données d'exemple (`ComboBoxSample`, « Item 1… ») malgré `Items`. Collée comme contrôle (`Control: Classic/ComboBox@2.4.0`) avec `DisplayFields: ["Value"]`, elle marche.

### 2.1 `ListBox`

`SelectMultiple` vaut vrai par défaut (catalogue), et c'est bien du choix multiple au player.

| Geste | Observé |
|---|---|
| clic sur « Deux » | sélectionné ; `Selected` = Deux, `SelectedItems` = Deux, `OnChange` 1 |
| ↓ | le focus (cadre pointillé) passe à « Trois », **sans sélection** ni `OnChange` |
| Espace | bascule « Trois » : `SelectedItems` = Deux,Trois ; `Selected` = Trois (dernier ajouté) ; `OnChange` 2 |
| ↓ puis Entrée | Entrée bascule aussi : Quatre ajouté ; `Selected` = Quatre ; `OnChange` 3 |
| Fin / Origine | focus sur « Dix » (la liste défile) / sur « Un », sans changer la sélection |
| Espace sur « Deux » déjà choisi | le retire : `SelectedItems` = Trois,Quatre ; `Selected` reste Quatre ; `OnChange` 4 |

Look : ligne choisie en bleu plein, texte blanc ; ligne survolée en bleu clair ; focus par un cadre pointillé. Verdict : ➕ (le clavier n'est pas rendu dans le runtime).

### 2.2 `Classic/DropDown`

| Geste (focus par Tab) | Observé |
|---|---|
| ↓, ↑, Entrée ou Espace, volet fermé | ouvre le volet, valeur inchangée |
| Alt+↓ | volet resté fermé |
| ↓ volet ouvert | la mise en avant descend et **`Selected` change aussitôt** (Deux, puis Trois), **sans `OnChange`** |
| Entrée volet ouvert | ferme ; `OnChange` déclenché une fois |
| ↓ puis Échap volet ouvert | ferme en **gardant** la nouvelle valeur (Quatre) ; `OnChange` déclenché |
| Échap sans changement | ferme, pas d'`OnChange` |

Verdict : ➕ (clavier non rendu dans le runtime). `aria-activedescendant` : passe DOM.

### 2.3 `Classic/DatePicker`

Fuseau du poste : `TimeZoneOffset()` = −60 (UTC+1).

| Contrôle | Réglage | Texte affiché | `JSON(SelectedDate)` |
|---|---|---|---|
| dp1 | `IsEditable` vrai, défaut | `18 novembre 2026` (aujourd'hui) | `"2026-11-18"` |
| dp2 | `Format: DateTimeFormat.LongDate`, `DefaultDate: Date(2025,3,15)` | `samedi 15 mars 2025` | `"2025-03-15"` |
| dp3 | `Format: "dd mmmm yyyy (ddd)"` | `15 mars 2025 (sam)` | `"2025-03-15"` |
| dp4 | `DateTimeZone.UTC` | **`14 mars 2025`** | `"2025-03-14"`, `Text(…, "yyyy-mm-dd hh:mm")` = `2025-03-14 01:00` |
| dp5 | `DateTimeZone.Local` | `15 mars 2025` | `"2025-03-15"`, `Text` = `2025-03-15 00:00` |

Saisie dans dp1 (`IsEditable` vrai), puis Tab ou Entrée :

| Texte saisi | `SelectedDate` | `OnChange` |
|---|---|---|
| `15 mars 2025`, `17 mars 2025`, `5 avril 2025`, `10 novembre 2026` | la date | oui |
| `15/03/2025`, `16/03/2025`, `03/18/2025`, `2025-03-19`, `6 avr. 2025` | **vide** ; le texte saisi reste affiché, sans message | oui, au passage à vide |

Seul le format affiché (`j mmmm aaaa`, mois en toutes lettres) est accepté. Ouvrir le calendrier depuis un texte refusé rétablit la dernière date valide (`OnChange`).

Calendrier :
- en-tête bleu (jour de la semaine, mois, jour en grand, année) ;
- navigation mois ◀ ▶ ;
- jours `dim` à `sam` (semaine commençant le dimanche) ;
- boutons `OK` / `Annuler` ;
- date choisie en bleu plein ;
- **jour courant (18) sur fond gris** quand il n'est pas choisi.

Clavier dans la grille :
- → et ↓ déplacent la date choisie (+1 jour, +7 jours), et l'en-tête suit ;
- Entrée valide et ferme ;
- Échap ou Tab ferme **sans** valider (la valeur reste l'ancienne).

Verdict : ➕ sur tous les points (le runtime ne gère ni `IsEditable`, ni `Format` autre que `ShortDate`, ni `DateTimeZone`, ni le jour courant, ni le clavier).

### 2.4 `Classic/ComboBox`

| Cas | Observé |
|---|---|
| `SelectMultiple` faux, clic sur « Deux » | le volet **se ferme** ; valeur en texte simple (pas de puce) ; `OnChange` 1 |
| réouverture | puce « Deux ✕ » en tête, recherche avec « Deux » en indication, ligne Deux en bleu |
| clic sur « Trois » | **remplace** Deux, ferme ; `SelectedItems` = Trois ; `OnChange` 2 |
| `SelectMultiple` vrai, clics Deux, Quatre, Trois | le volet **reste ouvert** et descend à mesure que les puces s'ajoutent ; `Selected` = **Trois (dernier choisi)** ; `SelectedItems` = **Deux,Quatre,Trois (ordre des choix)** |
| ↓ puis Entrée dans le volet | ↓ déplace le focus (cadre pointillé) ; Entrée bascule la ligne (Quatre retiré) ; `Selected` = Trois |
| Échap | ferme ; puces affichées « Deux Trois » sans ✕ |
| `Items` vide | volet ouvert à pleine hauteur, **vide, sans message** |
| `DisplayFields: ["Nom", "Code"]` | une seule ligne par élément, **seul `Nom`** (Alpha, Beta, Gamma) |
| clavier sur cb4 : ↓ ↓ Entrée | choisit Beta |

Verdict : ➕ (aucun de ces comportements n'est rendu dans le runtime). Pour les deux `DisplayFields`, le player n'affiche lui aussi que le premier : le runtime est conforme sur ce point.

## 3. Rendu des classiques

Écran `scrR3`. Cette passe ne lit que les valeurs et le visible ; le reste (mesures fines) va dans `RELEVES-DOM.md`.

### 3.1 `Toggle`

| Contrôle | Réglage | `Value` |
|---|---|---|
| tg1 | `Default: true`, `DisplayMode.Disabled` | **true** (rendu grisé) |
| tg2 | `Default: vTg`, `DisplayMode.Disabled`, vTg vide | false |
| tg2 | après `Set(vTg, !vTg)` (vTg vrai) | **true** : le nouveau `Default` est appliqué même désactivé |

Verdict : ✅. `Default` s'applique en `Disabled`, comme dans le runtime. Le rendu exact et `PressedFill` relèvent de la passe DOM.

### 3.2 `Rating`

`ShowValue: true`, `Default: 3` : 3 étoiles pleines sur 5. **Aucune valeur affichée** à côté des étoiles, ni au repos, ni au survol. Verdict : ➕ ; à confirmer au DOM (nœud texte caché ?).

### 3.3 `Timer`

`Duration: 3000` : affiche `00:00:00` au repos, compte au clic (`00:00:02`, `00:00:03`), puis s'arrête. `OnTimerEnd` est déclenché une fois et `Value` = 3000 à la fin. Région live : passe DOM.

### 3.4 `Attachments`

Formulaire `r3_4_frm` sur une ligne « PJ » sans pièce jointe : la carte affiche l'icône trombone. ⛔ La lecture de pièces existantes et l'icône selon le type n'ont pas été relevées : il faut une ligne avec des fichiers (pdf, docx, image), à joindre à la main ou pendant la passe DOM.

### 3.5 `AddMedia`

Au repos : texte `Appuyer ou cliquer pour ajouter une image` ; `Error` et `FileName` vides, avec et sans `UseMobileCamera`. ⛔ L'erreur à l'envoi (fichier refusé) n'est pas relevée : il faut envoyer un fichier, geste à faire pendant la passe DOM.

### 3.7 `DataTable`

`SelectedColor: Color.Red`, `Color: Color.Blue` : la ligne sélectionnée (Alpha au départ, Beta après un clic) a son texte **en rouge**, sur un fond bleu clair ; les autres lignes sont en bleu. `Selected` suit le clic. Verdict : ❌ face à la note « player : `rgb(36,36,36)` ». Ici, `SelectedColor` l'emporte (valeur exacte au DOM).

### 3.9 Supposés (vus à l'écran)

- `Arrow` variante `BackArrow` : flèche gauche dans un cercle cerné.
- `Circle` `BorderStyle.Dashed` et `Dotted` (épaisseur 4) : bordures tiretée et pointillée distinctes.
- `HtmlViewer` en `Disabled` : fond gris, texte foncé.
- `Classic/Icon` `Color.Red` : icône rouge.
- `Classic/Slider` `Layout.Vertical` : piste verticale, poignée au milieu.
- Galerie horizontale `ShowNavigation: true` : bouton gris « › » à droite, centré en hauteur, et barre de défilement horizontale.

Mesures : passe DOM.

## 4. Modernes et conteneurs

Écran `scrR4`.

### 4.1 Refus de Studio

Contrôles collés avec `Items: ["a","b"]`. Messages lus dans le vérificateur d'application, puis les contrôles ont été supprimés.

| Contrôle | Propriété | Message de Studio |
|---|---|---|
| `ModernDropdown` | `Default: 123` | `Formule non valide. Une valeur compatible avec « Items » est attendue.` |
| `ModernCombobox` | `DefaultSelectedItems: [1, 2]` | idem |
| `ModernRadio` | `Default: 123` | idem |
| `ModernTabList` | `Default: 123` | idem |
| `ModernDropdown` | `Default: Set(zz, 1)` | `Fonction de comportement dans une propriété non-comportementale. Vous ne pouvez pas utiliser cette propriété pour modifier des valeurs ailleurs dans l’application.` |
| `ModernCombobox` | `Items: Set(zz2, ["a"])` | idem (plus `Le nom n’est pas valide. « Value… »` sur `ItemDisplayText`) |

Verdict : ✅ (refus à la compilation, textes exacts).

### 4.2 `ModernCombobox` : bouton ✕

- Le ✕ ne paraît pas au repos ni au survol. Il paraît quand le champ a le focus (volet ouvert) et qu'il y a une valeur, à droite du champ de recherche. En choix multiple, il paraît dès l'ouverture quand des éléments sont cochés.
- Clic sur ✕ (choix simple, valeur « Deux ») : la valeur est vidée (`Selected` vide), **`OnChange` est déclenché**, le volet reste ouvert sans coche.
- Choix multiple : cases à cocher dans le volet ; fermé, il affiche `Un, Trois` (`MultiValueDelimiter` par défaut `", "`).

Verdict : ➕.

### 4.3 `ModernNumberInput` vidé

`Default: 5`, champ vidé (Ctrl+A, Retour arrière) puis clic ailleurs : `Value` **vide** (`IsBlank` vrai), `OnChange` déclenché une fois, champ affiché vide. Verdict : ✅ (le runtime envoie blank).

### 4.4 `ModernDatePicker`

| Cas | Observé |
|---|---|
| `Format: DatePickerFormat.Short`, 15/03/2025 | texte `15 mars 2025` |
| `Format: DatePickerFormat.YearMonth` | texte `mars 2025` |
| `IsEditable`, saisie `15032025` puis clic ailleurs | **texte gardé** (`15032025`), `SelectedDate` **vide**, pas d'`OnChange` |
| `IsEditable`, saisie `15032025` puis Entrée | le calendrier s'ouvre et prend la date du jour : `mercredi 18 novembre 2026`, `SelectedDate` = 2026-11-18, `OnChange` |

Verdict : ✅ (texte gardé, aucune date). ➕ Le format `Short` affiche le mois en toutes lettres, pas `15/03/2025`.

### 4.9 `Toolbar`

Avec les `Items` par défaut (New Primary, Edit, Delete `ItemDisabled`, Info), on voit quatre boutons avec icône et libellé ; New est en bleu plein, les autres sont discrets, et Delete est grisé. Clic sur Edit : `OnSelect` déclenché, `Self.Selected.ItemKey` = `edit`. Clic sur Delete : rien. Clic sur Info : `info`. Verdict : ➕ (`Items` n'est pas lu par le runtime).

### 4.10 `FluidGrid`

⛔ Non posé (il faut un modèle de cartes). Arrêt de tabulation et `FocusedBorderThickness` : passe DOM.

### 4.11 `GroupContainer` : enfant masqué

Conteneur auto horizontal, enfants A, B (`Visible: false`), C de 100 px : C suit A directement, **la place de B n'est pas gardée** (dans Studio comme au player). Verdict : ✅ pour le supposé « enfant masqué sorti du calcul ». Ombres : passe DOM.

### 4.13 `SetFocus` sur un conteneur

`SetFocus(r4_11_gc)` est refusé par Studio : `Le contrôle spécifié ne peut pas recevoir le focus. Il est peut-être situé sur un autre écran ou dans un contrôle de galerie ou de com[posant]…` (fin du texte tronquée dans l'infobulle). Verdict : ➕. Les noms accessibles calculés relèvent de la passe DOM.

### 4.5 à 4.8, 4.12, 4.14

DOM seulement : `RELEVES-DOM.md`.

## 5. Données et délégation

Écran `scrR5`, `Projets pp` (gd-dev, 306 lignes). Requêtes lues dans la surveillance en direct (Monitor) d'une session Studio en aperçu : onglets Demande et Réponse de chaque événement `Network`.

Valeurs du choix `pptst_statut` (API Web) : Brouillon 144950000, Actif 144950001, Clôturé 144950002, En pause 144950003. Pour départager valeur et libellé, `rel_003` a été passé à Brouillon et `rel_004` à Clôturé (`PATCH` par l'API Web).

### 5.1 Tri sur un choix

`Sort('Projets pp', Statut)` : **aucun avertissement de délégation** dans Studio.

| Ordre | 8 premières lignes (`Statut/pptst_nom`) |
|---|---|
| croissant | lignes sans statut d'abord (`/rel_001`, `/rel_002`, …) |
| décroissant | `En pause/Essai data 2`, `Clôturé/rel_004`, `Actif/Essai data 1`, `Brouillon/rel_003`, puis les vides |

Requêtes (`getRows`) :
- croissant : `GET …/api/data/v9.0/pptst_ppprojets?$orderby=pptst_statut asc&$select=pptst_nom,pptst_ppprojetid,pptst_statut&$count=true` ;
- décroissant : idem avec `$orderby=pptst_statut desc`.

Pas de `$top` : le `FirstN(…, 8)` est appliqué au client.

Verdict : ❌ face à « évalué sur les lignes en cache ». Le tri sur un choix est **délégué** (`$orderby` sur la colonne), donc trié par **valeur** de l'option (Actif avant Brouillon en décroissant), et les vides passent en tête dans l'ordre croissant.

### 5.2 `in` sur un choix multiple

- `"A" in Tags.Value` n'a pas été essayé.
- La forme `'Tags (Projets pp)'.A in Tags` est **acceptée** par Studio, avec l'avertissement `Avertissement relatif à la délégation. La partie « in » de cette formule peut ne pas fonctionner correctement sur des jeux de données volumineux.`
- Au player : `CountRows(Filter('Projets pp', 'Tags (Projets pp)'.A in Tags))` = 1. Choix : `A,B,C,D`.

Monitor :
- `getOptionSetItems` pour `Choices` ;
- puis `getRows` `GET …/pptst_ppprojets?$select=pptst_ppprojetid,pptst_tags&$count=true`, **sans `$filter`** ;
- puis les événements `Delegation` : `Filter`, « Formule non déléguée. 307 lignes analysées. », et `CountRows`, « Formule non déléguée. 1 lignes analysées. ».

Verdict : ✅ (non délégué, évalué sur les lignes lues).

### 5.6 `CountRows`

Pas besoin d'une table de 50 000 lignes : `CountRows` d'une table Dataverse entière n'est **jamais** un comptage exact.

- Studio : avertissement `CountRows peut renvoyer une val[eur]…` (texte tronqué).
- Requête (`getScalarResult`) : `GET …/api/data/v9.0/RetrieveTotalRecordCount(EntityNames=["pptst_ppprojet"])`.
- Réponse : `{"EntityRecordCountCollection": {"Count": 1, "IsReadOnly": false, "Keys": ["pptst_ppprojet"], "Values": [0]}}`.
- Résultat : `CountRows('Projets pp')` = **0** au player comme dans l'aperçu, à chaque appel, alors que la table a 306 lignes. C'est le décompte instantané que Dataverse tient en cache et rafraîchit périodiquement : ici, il n'a pas encore été calculé.

Verdict : ✅ sur le principe (nombre en cache), et ➕ : c'est vrai **quelle que soit la taille**. Une table récente peut valoir 0.

### 5.3 à 5.5

⛔ Non relevés : sources SQL Server, Excel et SharePoint sur GOULWEN-DEV, prévues pour la fin. Il faut une app dans cet environnement.

## 6. Transitions

DOM seulement : `RELEVES-DOM.md`.

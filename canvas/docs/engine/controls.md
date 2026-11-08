# Contrôles

Comportement des contrôles : saisie, listes de choix, galeries, formulaires, composants locaux, timers. Parties de `Runtime` (`partial`), appelées par `ComputePropertyAsync` ([runtime](runtime.md)). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Runtime.Controls.cs` | saisie, listes de choix, `SetProperty`, `Reset` |
| `Runtime.Galleries.cs` | ligne courante, `ThisItem`, `Selected`, `Select` |
| `Runtime.Forms.cs` | mode, cartes, validation, `SubmitForm` |
| `Runtime.Components.cs` | composants locaux |
| `Runtime.Timers.cs` | horloge virtuelle, timers |

## Saisie

Table `Inputs` : contrôle (type catalogue) → (sortie, entrée qui l'initialise). Ex. `ModernTextInput` : `Text` ← `Default` ; `ModernDatePicker` : `SelectedDate` ← `DefaultDate`. La sortie vaut la valeur saisie (`_overrides`), sinon la formule de l'entrée.

`SetPropertyAsync("Ctrl.Prop", v)` : range la valeur saisie (`SetInputAsync`), puis joue `OnChange` (`OnCheck` / `OnUncheck` pour un booléen). Une saisie garde l'entrée du moment (`_entries`) : si l'entrée a changé, la sortie vaut l'entrée et la saisie est effacée (`InputOrNewEntryAsync`, à la lecture, et en fin d'action pour toutes les saisies : `SettleInputsAsync`). `OnChange` venu de l'UI (`ChangeAsync`) : seulement si la sortie diffère de celle du dernier `OnChange` (`_committed`), sinon de l'entrée. `ResetControl` : efface les saisies du contrôle ; galerie : sélection par défaut ; timer : arrêt, `Value` à 0.

**Clé d'une saisie** (`KeyAsync`, aussi clé d'une cellule : [runtime](runtime.md#réactivité)) : `Contrôle.Propriété`, suffixée de l'identité des lignes des galeries qui l'englobent (`RowId` : `#@3`, `#pptst_ppprojetid=<guid>`, `#@3#@1` en galeries imbriquées ; une saisie suit son enregistrement ; propriété d'une galerie hors de ses lignes : celles des galeries externes seulement), préfixée de l'instance pour un contrôle interne d'un composant, dont les lignes sont aussi celles des galeries qui englobent l'instance (`Enclosing` : `cmpLigne/lblValeur.Text#@2`).

## Listes de choix

Table `Selections` : contrôle → (entrée par défaut, `Pick`, première ligne si défaut absent). `Pick` : `Text` (valeur de la colonne `Value` ou de la première), `Record`, `Table`. `SelectionPropertyAsync` calcule `Selected`, `SelectedItems`, `SelectedText` d'après `Items`, les saisies (`SetProperty` sur `Selected`) puis l'entrée par défaut. Les lignes sont comparées champ à champ (`Same`), colonnes table ignorées.

## Galeries

État : `_rows` (ligne en cours d'évaluation, 1 = première), `_selected` (ligne choisie : identité et dernière position, clé = galerie + lignes des galeries englobantes : `SelectionKeyAsync`).

- `Lines` (`LinesAsync`) : lignes de `Items`, identités et positions, calculées une fois par valeur de `Items` (gardées avec sa cellule).
- **Pagination** : une galerie sur une table de l'app (`Paged` : `Items` cite une table du `.msapr`, collections locales exclues) ne charge que `PageSize` (100) lignes ; `LoadMore` (appelé par `ViewportAsync`) ajoute des paquets de 100 quand la fenêtre approche de la fin des lignes chargées (`PageMargin` = 20). Lignes chargées par cellule de `Items` (une galerie imbriquée pagine par ligne englobante), atome `p:<galerie>` ([runtime](runtime.md#réactivité)). Relevé dans Studio. Une valeur de `Items` neuve — écriture, `Refresh`, requête changée — recharge la galerie : chargement remis à `PageSize` et fenêtre au début (`ResetWindow`, [publication](runtime.md#réactivité)) — relevé au player publié ; la preview de Studio garde le chargement ([support](../support.md#galeries)).
- `RowId` : identité d'un enregistrement : `clé=valeur` s'il porte la clé primaire d'une table du `.msapr`, sinon `@n`, attribué à l'objet (`ConditionalWeakTable` : un enregistrement recréé, même identique, en reçoit une autre). `RowKeyAsync` : celle de la ligne en cours, pour les clés.
- `Selected` (`SelectedRecord`) : colonnes de la ligne et contrôles du modèle (`ControlRecord` lié à la ligne : `PropertyInRowAsync`) ; `__Row` : colonnes seules ; `__Copy` : `Selected` avec les valeurs des contrôles copiées (`Copy`) ; cibles de la réécriture de `Patch` et `Collect`. Formulaire : `Item` réduit aux colonnes de sa source.
- `RowAsync` : ligne en cours, sinon sélectionnée.
- `SelectedRowAsync` : choisie (`Select`), là où est son enregistrement ; disparu : la ligne à sa dernière position, qui devient la sélection ; sinon `Default`, sinon la première ; 0 si vide. La position est mise à jour à chaque lecture. Divergence non départagée : `Remove` du sélectionné avec renommage du suivant dans la même action donne la première ligne au player ([support](../support.md#galeries)). Une sélection portée au-delà des lignes chargées qu'un rechargement écarte est perdue (non relevé).
- `InRowAsync(galerie, ligne, action)` : évalue dans une ligne.
- `ThisItemAsync(scope, isSelected)` : ligne de la galerie (avec `IsSelected` si la formule s'en sert, pour garder la ligne de la table dans `Patch(T, ThisItem, …)`), ou enregistrement du formulaire.
- `GalleryPropertyAsync` : `Selected`, `AllItems` (lignes chargées d'une galerie paginée), `AllItemsCount`.
- `SelectAsync(e, ligne?, enfant?)` : `Select(contrôle)` joue son `OnSelect` ; `Select(galerie, ligne, contrôle?)` sélectionne la ligne puis joue l'`OnSelect` du contrôle (ou de la galerie) dans cette ligne ; un contrôle de galerie sélectionne aussi sa ligne.
- Un contrôle lu hors de sa ligne (ailleurs dans l'écran, ou dans une ligne d'une autre galerie) vaut celui de la ligne sélectionnée.
- Propriété de la galerie elle-même : hors de ses lignes (`OutsideRows` : `Items`, `Default`, formule sans `ThisItem`), sinon propre à chaque ligne (`TemplateFill`…).
- Galeries imbriquées : les `Items` de l'intérieure voient le `ThisItem` de l'extérieure ; sélection et saisies propres à chaque ligne extérieure.

## Formulaires

`FormState` par formulaire (`_forms`) : `Mode`, `Record` (soumis), `LastSubmit`, `Error`, `ErrorKind`. `IsForm` : `Form`, `FormViewer`. Carte (`IsCard`) : enfant direct d'un formulaire avec `DataField`.

- Enregistrement affiché (`FormRecordAsync`) : vide en mode New, sinon le dernier soumis, sinon `Item`.
- Mode initial : `FormViewer` : View ; sinon `DefaultMode`, à défaut Edit.
- `FormPropertyAsync` : `Mode`, `DisplayMode` (sans formule : View en mode View, sinon Edit), `Updates`, `Unsaved` (une saisie dans le formulaire), `LastSubmit`, `Error`, `ErrorKind`, `Valid`. `ThisItem` des cartes : `FormRecordAsync`.
- `CardValidAsync` : invalide si `Required` et `Update` vide. Les contraintes de la colonne ne rejettent rien (le champ de saisie tronque). `Valid` du formulaire : toutes les cartes.
- `UpdatesAsync` : `DataField` de chaque carte → valeur de son `Update` ; `null` si une carte est en erreur.
- `SubmitAsync` : mode View : sans effet. Formulaire invalide : rien d'écrit, `Error`, `ErrorKind.Validation`, `OnFailure`. Sinon `Patch` (Edit) ou `Collect` (New) dans `DataSource`, puis `OnSuccess` (le formulaire passe en Edit sur l'enregistrement soumis) ou `OnFailure` (`ErrorKind.Sync`, erreur notée pour `Errors`).
- `FormActionAsync` : `NewForm`, `EditForm`, `ViewForm`, `ResetForm` (`ResetFormControls` efface les saisies des cartes), `SubmitForm`.

## Composants

Définition (`Element` de kind `Component`) : un écran dont les propriétés personnalisées sont celles de l'élément. Pile `_instances` : instance en cours.

- `InInstanceAsync(instance, action)` : évalue pour une instance ; dans une formule de la définition, `cmpX` désigne l'instance en cours.
- `ComponentPropertyAsync` : propriété de la définition lue dans une instance, ou propriété d'instance sans formule propre : celle de la définition, évaluée pour l'instance. Entrée : formule de l'instance, sinon `Default` de la définition.
- `CallComponentAsync(composant, fonction, args)` : corps dans la définition (`OutputFunction`, `Action`) ou sur l'instance (`InputFunction`, `Event`, sinon `Default`). Paramètres en portée (locals). Corps de l'instance évalué dans la portée de l'app. Sans corps : `true` (comportement) ou vide.
- `ResetComponentAsync` : efface les saisies préfixées `instance/`, puis `OnReset` de la définition.
- Composants de bibliothèque : définitions chargées avec celles de l'app ([chargement](loading.md)), exécutées ici comme des composants locaux ; bibliothèque introuvable : instance opaque.

## Timers

Horloge virtuelle en ms. Le temps n'avance qu'à la fin d'une étape de test (`AdvanceTimersAsync`, appelée par `TestRunner`) : jusqu'à la prochaine échéance des timers de l'écran courant ; ceux des autres écrans sont en pause. Horloge de l'hôte (`Clock`, temps réel du [runtime de dev](hosting.md)) : `AdvanceTimersAsync` n'atteint que les échéances passées, `NextTimerEnd` donne la prochaine.

- État : `_running` (démarrage, échéance), `_starts` (`Start` à la dernière observation), `_values` (`Value` affichée), `_paused` (temps écoulé d'un timer arrêté).
- `ShowTimersAsync(écran)` : démarre les timers en `AutoStart` ou `Start` vrai.
- Fin d'étape : `Start` passé à vrai : démarrage (`OnTimerStart`) ; à faux : arrêt (la `Value` est figée, le démarrage suivant reprend).
- Échéance (démarrage + `Duration`) : `OnTimerEnd`, redémarrage si `Repeat`.
- `Value` : temps écoulé, relevé à chaque avancée seulement ; `OnTimerStart` voit la valeur précédente.
- `ResetTimer` : arrêt, `Value` à 0.

## Étendre

- Contrôle de saisie : une ligne dans `Inputs`.
- Liste de choix : une ligne dans `Selections`.
- Nouveau contrôle à état propre : méthode `XxxPropertyAsync` dans un nouveau `Runtime.Xxx.cs`, branchée dans `ComputePropertyAsync` ; état remis à zéro dans `ResetControls` ; lu et écrit avec un atome ([runtime](runtime.md#réactivité)).

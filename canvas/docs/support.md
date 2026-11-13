# Ce que le runtime prend en charge

Comportements reproduits, par thème, avec leurs limites. Chaque comportement a été relevé dans la doc Microsoft ou vérifié dans Power Apps. Implémentation : [engine](engine.md). [Retour](README.md)

Hors de ces thèmes : une formule qui dépend d'un élément non géré fait échouer le cas avec son erreur ; une fonction canvas non listée donne « non pris en charge par le runtime ».

## Sommaire

[Saisie](#saisie) · [Listes de choix](#listes-de-choix) · [Galeries](#galeries) · [Formulaires](#formulaires) · [Composants](#composants) · [Timers](#timers) · [Navigation et app](#navigation-et-app) · [Réactivité](#réactivité) · [Tables](#tables) · [Délégation](#délégation) · [Connecteurs tabulaires](#connecteurs-tabulaires) · [Connecteurs](#connecteurs) · [Fonctions](#fonctions) · [Test Studio](#test-studio) · [Rendu](#rendu) · [Moteur Power Fx](#moteur-power-fx)

## Saisie

`SetProperty`, puis `OnChange` (`OnCheck` / `OnUncheck` pour un booléen). La sortie d'un contrôle de saisie (`TextInput.Text`, `Toggle.Value`, `Checkbox.Checked`, `DatePicker.SelectedDate`…, classiques et modernes) vaut la valeur saisie, sinon son entrée (`Default`, `DefaultDate`). Une entrée qui change (variable, enregistrement) remplace la saisie, sans `OnChange`. `Reset` efface la saisie. Depuis une UI : saisie et `OnChange` séparés ; `OnChange` seulement si la sortie a changé depuis le dernier ([protocole](protocol.md#ce-que-lui-doit-faire)). Dans une galerie, la saisie est propre à chaque ligne.

## Listes de choix

`Classic/DropDown`, `Classic/ComboBox`, `Classic/Radio`, `ListBox`, et les modernes `ModernDropdown`, `ModernCombobox`, `ModernRadio`, `ModernTabList` : `Selected` et `SelectedItems` d'après `Items` et l'entrée par défaut (`Default`, `DefaultSelectedItems`) ; à défaut d'entrée, la première ligne pour `Classic/DropDown` et `ModernTabList`, aucune pour les autres (relevé : `ModernDropdown`, `ModernCombobox`, `ModernRadio` sans sélection). `SetProperty(dd.Selected, {…})`. Depuis une UI : choix par l'identité des lignes de `Items`, puis `OnChange` si la sélection a changé.

## Galeries

- `ThisItem` (avec `IsSelected` si la formule s'en sert), `Selected` (ligne choisie, sinon `Default`, sinon la première), `AllItems`, `AllItemsCount`.
- `Select(galerie, ligne, contrôle?)` sélectionne la ligne et joue le `OnSelect` du contrôle dans cette ligne.
- Un contrôle lu hors de sa ligne (ailleurs dans l'écran, ou dans une ligne d'une autre galerie) vaut celui de la ligne sélectionnée.
- Sélection et saisies suivent l'enregistrement tant qu'il est présent (tri, ajout, `Patch`, `Refresh`) : clé primaire d'une table, enregistrement lui-même dans une collection. Une fois l'enregistrement sélectionné disparu, leur sort dépend du **nombre d'opérations d'écriture sur la source dans la même action** (relevés N1 et N10 au player publié ; une opération = un appel de `Remove`/`Patch`/`Update`/`ClearCollect`/`Refresh`, pas par ligne ajoutée) :
  - **deux opérations ou plus** (le `Remove` du sélectionné accompagné d'une autre écriture, sur la table ou la collection) : la galerie retombe sur la **première** ligne — table et collection, triées ou non.
  - **une seule opération** : une **table** de l'app (ou une galerie **triée** `Sort`) ne retrouve plus sa sélection — `Selected` **vide** ; le `Remove` seul d'une ligne du milieu comme de la dernière laisse une table sans sélection. Une **collection** non triée garde la **position** : la ligne à la place de la disparue reprend la sélection, et `ClearCollect` avec une ligne insérée avant suit aussi la position (pas l'identité).
  - **sans écriture** (recherche qui écarte la ligne sélectionnée) : la ligne à sa position, bornée à la dernière ; liste vide, pas de sélection, qui reprend quand la liste se remplit.
  Limite : la position et le compte sont relevés à la lecture de la sélection ; deux suppressions sans lecture entre elles partent de la position d'avant la première.
- `Selected` porte aussi les contrôles du modèle (`Galerie.Selected.txtNom.Text`, lu dans la ligne sélectionnée). D'où, comme dans Studio : `Remove(collection, Galerie.Selected)` ne trouve pas la ligne (erreur), `Patch(collection, Galerie.Selected, …)` et `Remove(table, Galerie.Selected)` (clé primaire) la trouvent ; `Remove(collection, ThisItem)` la retire ; un formulaire dont `Item` est `Galerie.Selected` écrit la ligne ; `Collect(collection, Galerie.Selected)` ajoute la ligne ; `Update(collection, Galerie.Selected, …)` ne trouve pas la ligne et ne fait rien, sans erreur (comme toute ligne introuvable d'une collection). Une collection remplie par `Collect(…, Galerie.Selected)` a aussi les colonnes des contrôles, avec leurs valeurs copiées au moment du `Collect`.
- `TemplateHeight`, `TemplateWidth` : `TemplateSize` dans le sens du défilement, la galerie moins ses deux `TemplatePadding` dans l'autre (relevé : verticale 300 × 400 → 290 × 280, horizontale 400 × 190 → 320 × 180) ; le sens vient de `Layout`, que la variante fixe. `VisibleIndex` : première ligne au moins en partie visible, d'après le défilement de l'UI ; 1 au chargement, la ligne de `Default` si elle est posée (la galerie s'affiche défilée jusqu'à elle), gardé quand `Items` change sans rechargement.
- **Hauteur flexible** (variante `VariableHeight` ou `BrowseLayout_Flexible_*`, verticale) : chaque ligne à la hauteur de son contenu, pas = contenu + `TemplatePadding`, décalages cumulés (relevé galF : libellé `AutoHeight` 52/93/135/156 + bouton 24 + pas 5 → 81/122/164/185, total 552). Le front mesure le bas du contenu (max `Y + Height` des contrôles de la ligne) et le rend ; `TemplateHeight` reste nominal en formule (relevé : 340). Le player rend la ligne à contenu + 1 et l'espacement à 4 (somme 5) : le runtime rend le contenu et l'espacement entier, mêmes pas et total.
- Galeries imbriquées : les `Items` de l'intérieure voient le `ThisItem` de l'extérieure ; sélection et saisies de l'intérieure propres à chaque ligne extérieure.
- Une galerie sur une table de l'app (Dataverse, liste SharePoint, table SQL, tableau Excel) ne charge que 100 lignes : `AllItems` et `AllItemsCount` les donnent, puis 100 de plus quand la fenêtre de l'UI approche de la fin (relevé dans Studio). Une collection locale donne toutes ses lignes. **Rechargement** (relevé au player publié) : une écriture dans la table, un `Refresh` ou une requête changée (nouvelle recherche) rechargent une galerie **non triée** — le chargement repart de 100, le défilement revient en haut, et les relectures réseau ne demandent que la première page (`odata.maxpagesize=100`) ; si la sélection était portée au-delà des lignes rechargées, elle retombe sur la **première** ligne (relevé N10). Une galerie **triée** (`Sort`) ne se recharge pas : elle garde ses lignes chargées et son défilement, mais **perd sa sélection** (`Selected` vide) dès qu'une écriture ou un `Refresh` touche sa source. Divergences : la preview de Studio **garde** le chargement après une écriture ou un `Refresh` (le runtime suit le player) ; dans le player le compteur d'une galerie non triée retombe à **200**, pas à 100, cause non établie — le runtime retombe à 100, sa valeur de premier chargement. Limites : les lignes sont tronquées en mémoire (la source est lue une fois, 500 lignes au plus, pas par paquets) ; le défilement lui-même (retour en haut, saut vers ~200 après un `Refresh` au player) relève d'une galerie rendue, non mesuré ici ; la pagination SharePoint est relevée (liste de 250 éléments sur GOULWEN-DEV : mêmes pages de 100, `$skiptoken` sur l'`ID` de la dernière ligne — RELEVES-STUDIO « Pagination SharePoint d'une galerie »).

## Formulaires

`ThisItem` des cartes (`Item`, vide en mode New), `Mode`, `DisplayMode`, `Updates` (`Update` de chaque carte, par `DataField`), `Unsaved`, `LastSubmit`, `Error`, `ErrorKind`. `Form` et `FormViewer` sont rendus (`FormViewer` : mode View par défaut).

- **Disposition** (relevés Screen11/Screen16) : les cartes suivent leur ordre en lignes de `NumberOfColumns` (défaut 3). `X` = index de colonne × `floor(Form.Width / NumberOfColumns)` — le `X` du YAML est l'index de colonne, pas des pixels ; `Y` = somme des hauteurs des lignes précédentes ; `Height` = hauteur de sa ligne (la carte la plus haute). `Width` est déclarée : Studio l'écrit à la génération, les cartes ne s'étirent pas en largeur. `Layout` Vertical/Horizontal : même disposition (aucune différence relevée). `Columns` n'existe pas (illisible en formule dans Studio). Pas de grille CSS : cartes en position absolue.
- **Hauteur d'une carte** : bas du contenu (max `Y + Height` des enfants visibles), les libellés `AutoHeight` à leur hauteur mesurée. En View, `ErrorMessage` sort du calcul et `StarVisible` compte pour 0 (l'étoile se rend 0×0). Sans `Item` (mode Edit) : géométrie des cartes blank, le formulaire affiche « Aucun élément à afficher ».
- **`Error` d'une carte** : champ requis vide → « <DisplayName> est obligatoire. », sinon vide. Lu par le `BorderColor` du champ (`If(IsBlank(Parent.Error), …, Color.Red)`) et le texte de son `ErrorMessage`.
- **Validation** : une carte est invalide si elle est `Required` et que son `Update` est vide. Les contraintes de la colonne ne la rendent pas invalide (dans Studio, le champ de saisie tronque). `Valid` du formulaire : toutes ses cartes.
- **`SubmitForm`** : formulaire invalide : rien d'écrit, `Error` (message listant les champs en erreur, `ErrorKind.Validation` = 11), puis `OnFailure`. Sinon `Patch` (mode Edit) ou `Collect` (mode New), puis `OnSuccess` ou `OnFailure` (`ErrorKind.Sync`). Sur succès le formulaire repasse en Edit et **réaffiche son `Item`**, pas la ligne créée (`LastSubmit` porte la ligne soumise). Sans effet en mode View.
- **`Error` persistant** : le message d'échec reste après correction du champ et après un changement de mode (relevé en Edit) ; seuls une soumission réussie et `ResetForm` l'effacent.
- `NewForm`, `EditForm`, `ViewForm`, `ResetForm` (`ResetForm` vide `LastSubmit`, joue `OnReset`).
- **Mode View** : les propriétés des cartes et de leurs contrôles lues de l'extérieur restent celles d'Edit (`DisplayMode`, `Visible` de l'étoile) ; le rendu, lui, suit le mode du formulaire (champs sans bordure en lecture seule, étoile 0×0, message masqué). La saisie est refusée.
- **Limites** : le message global à plusieurs champs en erreur joint les noms par `, ` (non relevé) ; `NewForm`/`ViewForm` gardent l'erreur comme `EditForm` (non relevé) ; `FluidGrid` n'est pas une variante de `Form` (absent du catalogue, non posé). Le look du libellé « Aucun élément à afficher » n'est pas relevé.

## Composants

Composants **locaux** : une formule de la définition s'évalue pour l'instance en cours (`cmpX.Prop` la désigne).

- Entrée : formule de l'instance, sinon `Default` de la définition.
- `OutputFunction`, `Action` : corps dans la définition. `InputFunction`, `Event` : corps sur l'instance, sinon `Default`.
- Paramètres en portée ; saisies des contrôles internes propres à chaque instance. `Reset(instance)` efface ces saisies et joue `OnReset`.
- Instance dans une galerie : ses contrôles internes ont leurs valeurs et leurs saisies propres à chaque ligne.

Composants de **bibliothèque** (instance portant `ComponentLibraryUniqueName`) : leurs définitions sont lues dans `libraries/<Lib>/Src/Components/*.pa.yaml`, à la racine du projet (`<dossier de l'app>/../../libraries`, structure d'un projet pp-toolkit ; autre dossier : `--libraries`), et exécutées comme des composants locaux, y compris les bibliothèques citées par un composant de bibliothèque. Un composant est désigné par son nom, unique dans l'app comme dans Studio : une définition locale du même nom l'emporte, puis la première bibliothèque lue.

**Limites**
- Bibliothèque introuvable : instance opaque (nom connu, non typé), sans erreur de chargement.
- La copie publiée du composant dans le `.msapr` de l'app (`msapp/Components/<id>.json`) n'est pas lue : l'exécution se base sur les sources de la bibliothèque, une modification non publiée est donc prise en compte, alors que Studio exécute la copie.

## Timers

Horloge virtuelle en ms : le temps n'avance qu'après chaque étape de test, jusqu'à la prochaine échéance des timers de l'écran courant (ceux des autres écrans sont en pause).

- Démarrage (`OnTimerStart`) : l'écran s'affiche avec `AutoStart` ou `Start` vrai, ou `Start` passe à vrai.
- Échéance (démarrage + `Duration`) : `OnTimerEnd`, puis redémarrage si `Repeat`.
- `Value` : temps écoulé, relevé à chaque avancée, gardé en fin de cycle et vu par `OnTimerStart` au redémarrage.
- `Start` à faux fige `Value`, le démarrage suivant reprend ; `Reset` arrête le timer et remet `Value` à 0.

## Navigation et app

`App.OnStart`, écran de départ (`App.StartScreen`, sinon le premier), `Navigate` et `Back` (`OnVisible` / `OnHidden`, contexte), `App.ActiveScreen` (`Name` : son nom), formules nommées de `App.Formulas`, `Self`, `Parent`, `User()` et `Param(nom)` d'après `tests/_runtime.yaml`.

- **Thème** : `App.Theme`, `PowerAppsTheme` et les thèmes modernes de l'app sont typés comme dans Studio (`Name`, `Font`, `Colors` : 16 teintes de `Darker70` à `Lighter80`, et `PrimaryForeground`) et portent **les valeurs de l'app** : la rampe de marque est calculée depuis la clé, la torsion et le dynamisme que `References/ModernThemes.json` porte pour chaque thème (port du calcul du Theme Designer de Fluent UI v9), les thèmes prédéfinis — que l'archive ne décrit que par leur nom (`PowerAppsTheme`, `RedTheme`, `TeamsTheme`…) — prennent la rampe du produit relevée au player, `PrimaryForeground` est noir si la luminosité YIQ de `Primary` atteint 128, blanc sinon (relevé sur 17 thèmes), et le thème actif vient de la règle `Theme` de `Src/App.pa.yaml`. Les défauts du catalogue qui citent `App.Theme` publient donc la rampe de l'app (`Rectangle.Fill`, `Classic/Button`, `Image.BorderColor`…). Les noms Power Apps correspondent aux indices Fluent : `Darker70…Darker10` = 10…70, `Primary` = 80, `Lighter10…Lighter80` = 90…160. Le thème n'applique pas de valeurs par contrôle dans l'archive (aucun hex dans les contrôles publiés des exports, seul le nom du thème change) : c'est bien le runtime qui les calcule. Relevé teinte par teinte au player, torsion et dynamisme négatifs compris : le moteur reproduit aussi les écarts du calcul de Fluent (marche de chroma entre les teintes 140 et 150 à une vibrance de −47), ce sont ceux du joueur. Le record complet passe sur le fil par son champ `theme` ([protocole](protocol.md)) : le front en monte le `FluentProvider` de l'app, tokens internes compris ([frontend/layout](frontend/layout.md)). Le calcul porté et les mécanismes propres à Power Apps (verrou de la couleur principale, teintes retouchées, `PrimaryForeground`, police), avec les sept exports d'app qui servent de base aux relevés : [calcul du thème Fluent](fluent-theme-calcul.md).
  **Police** : `App.Theme.Font` est le texte de la liste CSS que l'archive porte (relevé : « 'Segoe UI', 'Open Sans', sans-serif »), et la propriété `Font` des contrôles classiques est typée en **texte**, bien que le catalogue la déclare en énumération — Studio y écrit précisément la règle `App.Theme.Font` quand il publie un contrôle classique. Une famille du menu (`Font.'Open Sans'`) y entre aussi, coercée en libellé : le front reçoit une valeur CSS applicable telle quelle, sans savoir ce qu'est un énuméré.
  Une teinte **retouchée à la main** dans le dialogue de thème est lue : l'archive porte alors `ColorOverrides`, un tableau de 16 cases alignées sur les indices de la rampe (10…160), vides sauf celle modifiée, qui remplace la teinte calculée — verrou ou pas, le reste de la rampe suivant le calcul. Torsion et dynamisme vont de −100 à 100 dans Studio (les curseurs du Designer de Fluent s'arrêtent à ±50) : l'archive porte l'entier saisi, le calcul le divise par 100 et le suit aux deux extrémités (91 et −71 relevés).
  **Limites** : un contrôle classique sans règle `Font` posée rend sa valeur par défaut (la liste du thème) alors que Studio affiche une case vide — divergence assumée, c'est la valeur publiée du player ; les thèmes classiques (`References/Themes.json`) ne sont pas lus : sans effet sur `App.Theme` ni sur les modernes, ils sont matérialisés par Studio dans les propriétés des contrôles classiques au moment où on les applique, le YAML les porte donc déjà (relevé). Seuls `Size` et `FontWeight` n'y sont jamais écrits : leur défaut est celui du player, le même sous tout thème (`Label`, `Classic/TextInput`, `Classic/DropDown`, `Classic/CheckBox`, `Classic/Radio`, `HtmlViewer` : 13 ; `Classic/Button` : 15, semi-gras), corrigé dans le catalogue là où la doc de Microsoft dit 21 ou 24. `Size` est en points (13 → `13pt`).
- **Tailles d'écran** : l'écran suit l'app par les **formules par défaut relevées des contrôles publiés des exports Studio** (catalogue `reference/app-screen.json`), que le moteur évalue comme celles de l'app :
  `Width = Max(App.Width, App.MinScreenWidth)` et `Height = Max(App.Height, App.MinScreenHeight)` ;
  `Size = 1 + CountRows(App.SizeBreakpoints) - CountIf(App.SizeBreakpoints, Value >= Self.Width)` (tailles nommées 1 à 4, puis 5, 6… au-delà) ;
  `Orientation = If(Self.Width < Self.Height, Layout.Vertical, Layout.Horizontal)` — donc Horizontal quand les deux sont égaux, là où la doc Microsoft (« Horizontal si Width > Height ») dirait Vertical : la formule relevée fait foi.
  `App.SizeBreakpoints` (table d'une colonne `Value`), `App.MinScreenWidth` et `App.MinScreenHeight` portent les valeurs que Studio pose selon le type de l'app (`DocumentAppType` du `.msapr`) : téléphone `[1200, 1800, 2400]` et 640, tablette ou web `[600, 900, 1200]` et 320 — coordonnées doublées pour le téléphone, d'après la doc ; valeurs relevées sur des apps neuves (téléphone au player, tablette en preview). Une formule que l'app pose sur ces propriétés les remplace.
  `Width`, `Height`, `Size` et `Orientation` ne sont écrits ni dans le code source de l'écran (`.pa.yaml` d'une app neuve : seulement `LoadingSpinnerColor`) ni dans son volet de propriétés — les formules par défaut du catalogue en sont la seule source (relevé).
  **Confirmé au relevé** : le compte strict au seuil (`Size` reste du côté inférieur à l'égalité : 600 → 1, 900 → 2, 1200 → 3), l'orientation d'un écran carré (horizontal), `Screen.Width/Height` égaux à `App.Width/Height` au-dessus du minimum, et le balayage d'une app téléphone au player (seuils `[983; 1800; 2400]`) : `Size` 2 jusqu'à 1799, 3 de 1803 à 2399, 4 au-delà, chaque valeur expliquée par la formule.
  **Limites** : `App.Size` n'existe pas dans Power Apps (relevé : erreur de formule), le moteur ne la porte pas ; un `DocumentAppType` hors des deux valeurs vues prend les défauts téléphone — le type **web** n'est pas créable par le portail (`form-factor=web` retombe sur un écran téléphone), ses défauts ne sont donc pas relevés ; la table des seuils n'arrive pas sur le fil, le protocole n'envoie pas de table.

- **Défauts des propriétés** : une propriété sans formule dans `Src/*.pa.yaml` prend la valeur que Studio a écrite dans l'archive (`Controls/*.json`), sinon le `defaultValue` du gabarit utilisé par l'app (`References/Templates.json`, nom et version du contrôle, `phoneDefaultValue` sur une app téléphone), sinon celui du catalogue embarqué. Le YAML de Studio n'écrit en effet que ce qui sort du défaut du gabarit : sans les deux premières sources, une app exportée en anglais rendrait les largeurs, hauteurs, tailles de texte et libellés français d'un autre Studio (`ModernText` à 200 × 50 en taille 26 et « Texte » au lieu de 150 × 32 en taille 15 et « Text »), et les positions qui en dépendent (`Radio1.X = Combobox1.X + Combobox1.Width + 25`). Les clés localisées que l'archive ne résout pas (`##Label_DefaultValue_Text##`) restent au catalogue. Un dossier dépaqueté dont le `.msapr` ne porte pas ces entrées garde les défauts du catalogue.
- **Médias de l'app** : les images de `References/Resources.json` du `.msapr` sont chargées (nom de la ressource, octets du fichier local, type de contenu d'après l'extension), et leurs noms sont des symboles globaux : `Image: =logo` se lie et vaut le nom, comme `SampleImage`, défaut du contrôle Image (ressource sans fichier : blank avec un hôte). Le moteur ne construit aucune URL : l'hôte sert les octets (`GET /media/<id>/<nom>` en dev) et passe une fonction d'URL au runtime (`RunContext.MediaUrl`), appliquée à la lecture d'une propriété de type `Image` à toute valeur qui nomme un média. Les noms étant déclarés en texte, un texte égal au nom d'un média (`Image: ="logo"`, une saisie qui vaut `logo`) est pris pour lui, là où Studio n'y verrait qu'une URL relative. Une URL ou une data URI passe telle quelle ; sans hôte (les tests), le nom reste le nom.
  Les images dans un enregistrement sont résolues : colonne image d'une table → record `{Full, Value}`, `User().Image` (URL). Colonne image Dataverse : deux URL que l'hôte sert en téléchargeant l'image à la demande, comme le player (`Value` : la miniature carrée de 144 px au plus que génère Dataverse, `Full` : le format réel ; colonne qui ne le garde pas : rien, mesures à 0, comme au player). Le player les nomme `appres://…` ; le runtime, des URL de son hôte : seule leur forme diffère, une formule ne lit ce texte que par concaténation ; la colonne seule là où une image est attendue (`Image: =ThisItem.Photo`) vaut sa miniature, comme dans Studio ; le contrôle Image mesure l'image téléchargée. Données en mémoire : l'image de la donnée dans les deux champs. Une URL externe (http, https, accessible sans authentification comme au player) est téléchargée par l'hôte pour les mesures du contrôle Image, une fois par session ; injoignable ou sans image : mesures à 0 et `EXIFOrientation` à 1, comme au player. Pendant le téléchargement, le player publie ces mêmes 0 puis la valeur finale ; le runtime attend la fin du téléchargement et ne publie que la valeur finale. Sous `pp-canvas test`, rien n'est téléchargé.

## Réactivité

La valeur d'une propriété suit ce qu'elle lit : variables, collections, tables, formules nommées, variables de contexte, saisies, sélection, formulaires, timers, écran courant. Une écriture met à jour les propriétés qui en dépendent, et une UI à l'écoute (`Runtime.OnUpdate`) reçoit en un lot ce qui a changé sur l'écran courant après chaque action (lignes des galeries par identité, valeurs des lignes visibles) : [détail](engine/runtime.md#réactivité).

- Les formules nommées sont à jour à chaque lecture.
- `Now()`, `Rand()` et les appels de connecteur sont recalculés quand ce qu'ils lisent change, pas à chaque lecture.
- **Limite** : les données d'une source modifiées par un tiers n'apparaissent qu'après `Refresh`, comme dans Power Apps.

## Tables

Tables **Dataverse** (`.msapr`) : typées (colonnes, choix, lookups, relations 1-N).

**Données d'exemple de l'app** (`StaticDataSourceInfo` du `.msapp`, comme `ComboBoxSample` et `RadioSample` que Studio crée à l'ajout d'une liste moderne) : table typée de son mini-schéma, lignes lues de l'archive ; `Items: =ComboBoxSample` se lie et rend ses lignes. Le contexte de test les premier (`tests/data`) ; écriture refusée, comme Studio (source `IsWritable` à false : non déclarée modifiable).

- Lignes lues dans leur source et gardées en cache, comme Power Apps entre deux `Refresh` (500 lignes au plus, le plafond par défaut). Une écriture est faite dans la source, puis dans le cache.
- Lookups et relations lus dans l'état courant de la table liée (un `Patch` de la ligne visée s'y voit).
- **Relations N-N** : `ManyToManyRelationships` du `.msapr` lus, colonne de relation posée **des deux côtés** (nom d'affichage de Studio, à défaut celui de la table de l'autre côté). Les lignes liées se lisent par la navigation (source en direct, ou suivi des associations en mémoire), non par un lookup dans la table liée ; lecture paresseuse et profondeur bornée, comme en 1-N. `Relate` / `Unrelate` sur une colonne N-N associent / dissocient par la source : association déjà présente ou dissociation sans objet : sans effet ni erreur, comme au player (relevé) ; ligne visée introuvable dans la table liée : `NotFound`, rien de changé (comme en 1-N). La clé `ManyToMany` des données de test charge les associations de départ (forme identique au seed DataWorld). Une colonne N-N lue dans la portée de ligne d'une fonction de table (`Filter('Essais pp', CountRows(Contacts) > 0)`, avec ou sans `As`, sur la source ou une collection copiée) est refusée à la compilation, comme dans Studio : « La colonne spécifiée n'est pas accessible dans ce contexte. » ; elle reste lisible sur un enregistrement (`First(…).Contacts`, `ThisItem.Contacts`).
- Une ligne est retrouvée par sa clé primaire (`Patch`, `Remove`, `SubmitForm`), sinon par ses champs de valeur simple ; clé générée à l'ajout, jamais modifiée ensuite.
- `Refresh` relit la source. `Set` et `UpdateContext` d'une table : copie détachée. `Clear` et `ClearCollect` refusés (collections seulement).
- `Patch(T, Defaults(T), {…})` ajoute la ligne, valeurs par défaut de la base comprises. Ligne avec clé introuvable (supprimée entre-temps, clé inventée) : recréée avec les seuls changements et sa clé — les autres champs de la base ne sont pas repris (relevé sur un texte, une date, une colonne de choix et une monétaire, ces deux dernières sans défaut : vides) ; une colonne **avec** défaut prend son défaut et le propriétaire devient l'utilisateur qui écrit — posés par la plateforme, pas repris de la ligne d'origine (relevé au player publié et sur le réseau : un seul `PATCH <entité>(<clé>)`, sans `If-Match`, `Prefer: return=representation`, le seul champ modifié dans le corps ; dans la réponse `createdon` = `modifiedon`, la ligne est bien créée, et les colonnes calculées sont recalculées) — comme le fait Dataverse (upsert). `Errors(T)` reste vide. Lookup vidé (ligne recréée ou non) : `"_<lookup>_value": null` dans le même `PATCH`, avec l'en-tête `AutoDisassociate: true`, et une ligne existante ne reçoit que les colonnes qui changent, comme au player (relevé sur le réseau). Non relevé : le propriétaire d'une ligne d'origine déjà à un autre utilisateur (non distingué au relevé).
- `Remove` d'une ligne absente de la source : erreur `ErrorKind.NotFound`, message de Studio (« Erreur réseau lors de l'utilisation de la fonction Remove : L'enregistrement spécifié est introuvable. Réponse du serveur : [<table>] Entity '<entité>' With Id = <clé> Does not Exist », nom logique de l'entité, le nom de schéma n'étant pas dans le `.msapr`), absente de `Errors(T)`. Ligne encore en cache mais supprimée de la source (en direct) : même erreur, et la ligne quitte le cache.
- **Contraintes à l'écriture** : texte plus long que la longueur maximale rejeté (`ErrorKind.ConstraintViolated`) ; `Update` sans colonne requise rejeté (voir `Update`).

**Collections** : les lignes visées par `Patch`, `Remove`, `Update`… sont retrouvées par leurs valeurs, colonnes table ignorées (choix multiple, relation). `Patch` d'une ligne introuvable : les seuls changements sont ajoutés, comme dans Studio. `Remove` d'une ligne introuvable : erreur `ErrorKind.NotFound` (« L'enregistrement spécifié est introuvable. »).

**Connecteurs tabulaires** : pas d'upsert (le service ne crée pas une ligne par sa clé) ; ligne absente de la source (supprimée entre-temps) : `Patch` rend l'erreur du service (`ErrorKind.Sync`, SharePoint : « Could not find list item. ») sans recréer la ligne, `Remove` une erreur `NotFound` (vérifié en direct).

**Limites**
- Sur les tables en mémoire, seules sont vérifiées à l'écriture la longueur maximale et les colonnes requises et la clé d'un `Update` (pas `MinValue`, `MaxValue`). En direct, le serveur vérifie le reste, avec son message.
- Propriétaire (`Owner`) des lignes simulées : l'utilisateur courant (`User()`).
- Studio ne lit que les colonnes utilisées par l'app : une ligne y a des colonnes vides (propriétaire…) que le runtime remplit.
- Contrôles hors catalogue, composants d'une bibliothèque introuvable, sources autres que celles ci-dessus : noms connus, non typés.

## Délégation

Comme Power Apps : ce qui se traduit est exécuté par la source sur toutes ses lignes ; le reste est évalué sur les lignes en cache (500 au plus).

**Dataverse** : `Filter`, `LookUp`, `Search`, `Sort`, `SortByColumns`, `FirstN`, `First`, `CountRows`, `CountIf`, et `Sum`, `Average`, `Min`, `Max` d'une colonne nombre.

- Composition de l'intérieur vers l'extérieur : `FirstN(Sort(Filter(T, …), …), n)` = une requête (`$filter`, `$orderby`, `$top` en direct) ; `Sum(Filter(T, …), Colonne)` = un agrégat (`$apply`).
- Rien ne se compose après un nombre de lignes fixé (`Filter(FirstN(T, 3), …)`, `Sum(FirstN(T, 3), …)` : sur ces 3 lignes).
- **Conditions traduisibles** : comparaison d'une colonne (texte, nombre, booléen, date, choix, guid, clé d'un lookup : `Projet.'Projet pp' = …`) à une valeur qui ne dépend pas de la ligne, `IsBlank`, `StartsWith`, `in` (texte contenu, liste de valeurs), `And`, `Or`, `Not`. Tri sur une colonne texte, nombre, booléen, date ou guid.
- **Sémantique de Dataverse** (relevée en direct, reproduite en mémoire) : textes comparés et triés sans tenir compte de la casse ni des accents (`Nom = "elan"` trouve « Élan ») ; colonne vide différente de toute valeur (`<>`), ni inférieure ni supérieure, triée avant les valeurs (après en ordre décroissant).
- **Comptages et agrégats** : 50 000 lignes au plus, au-delà erreur `ErrorKind.Sync` ; colonne vide ignorée ; sans aucune valeur, 0 ; moyenne d'une colonne entière tronquée.
- Une ligne obtenue par délégation, hors du cache, s'écrit et se supprime par sa clé, sans entrer dans le cache.

**Connecteurs tabulaires** : `Filter`, `LookUp`, `Search`, `Sort`, `SortByColumns`, `FirstN`, `First`, et `Sum`, `Average`, `Min`, `Max`, avec les fonctions de filtre (`eq`, `startswith`, `contains`, `and`…), les agrégats (`sum`, `average`… : SQL Server, `$apply`) et les tris que Studio a enregistrés pour la table et chaque colonne.
- Une source sans `and` (Excel) n'accepte qu'une condition par requête.
- `IsBlank`, `CountRows`, `CountIf` évalués sur les 500 premières lignes ; la comparaison à `Blank()` est déléguée (`eq null`).
- **Sémantique de SharePoint, SQL Server, Excel** : textes comparés sans tenir compte de la casse mais **avec** les accents (`cr96f_marque = "Elan"` ne trouve pas « Élan »), triés sans tenir compte ni de l'une ni des autres ; colonnes vides comme Dataverse ; agrégat sans valeur : 0.

**Limites** : `CountRows` d'une table entière de plus de 50 000 lignes en erreur (Power Apps lit un nombre approché mis en cache par Dataverse) ; agrégat d'un calcul (`Sum(T, Prix * Quantité)`) ou d'une date, `ShowColumns` / `AddColumns` sur une requête déléguée, tri sur un choix ou un lookup, `in` sur un choix multiple, condition sur une colonne N-N (`CountRows(ligne.'Contacts') > 0`) : évalués sur les 500 lignes en cache. Une colonne N-N n'est pas comparable à une valeur (le serveur ne traduit ni filtre lambda `any` / `all`, ni `$expand` d'une navigation N-N — [DataWorld](../../database/docs/api.md)) : rien n'est délégué sur ce type de condition, elle tombe sur les lignes lues.

## Connecteurs tabulaires

Listes SharePoint, tables SQL Server, tableaux Excel. Schéma, noms d'affichage, capacités de délégation et adresse sont ceux que Studio enregistre dans le `.msapr` (OData v3 pour SharePoint, v4 pour SQL Server et Excel).

- **Types** : texte, nombre, date, date-heure (SQL Server : sans fuseau, relue telle quelle), booléen. Choix, personne, image et recherche de SharePoint en records (`ThisItem.cr96f_moteur.Value`) ; choix et personnes multiples en tables (`Concat(ThisItem.Test_x002d_choix, Value, ", ")`). Un tableau Excel est tout en texte, comme le connecteur le lit.
- **Clé** : générée par la source (`ID` de SharePoint, identité SQL Server, `__PowerAppsId__` d'Excel), ou colonne choisie d'un tableau Excel (`PkColumnName`, requise à l'ajout). Colonnes système en lecture seule.
- **Écriture** : ajout rejeté si une colonne requise est vide (`ErrorKind.MissingRequired`), même avec une valeur par défaut SQL Server (`NOT NULL DEFAULT`), comme Studio ; texte trop long : « La valeur ne peut pas compter plus de 100 caractères ».
- Même sémantique de table que Dataverse (cache, `Refresh`, écritures), sans lookups ni relations.

**Limites**
- SharePoint : pièces jointes non typées ; `Choices` d'une colonne de liste vide (ses valeurs ne sont pas dans le `.msapr`) ; personne et image écrites telles quelles, sans vérification.
- Excel en direct : le connecteur relit ses lignes d'un cache quelques secondes après une écriture (une ligne juste ajoutée n'est pas encore lue par une requête déléguée, comme dans Studio) ; un filtre sur une colonne dont le nom contient un espace est refusé par le service (pas en mémoire) ; une colonne du classeur absente du schéma de Studio aussi (« Impossible de faire correspondre les colonnes ») ; date illisible (cellule d'un autre format) lue vide, en erreur dans Studio.

## Connecteurs

Office 365 Users, Outlook…, connecteurs personnalisés, d'après leur description WADL enregistrée dans le `.msapr`. Chaque opération est une fonction de l'espace de noms du connecteur : `'Utilisateursd’Office365'.UserProfileV2(id, {'$select': "mail"})`.

- Paramètres obligatoires en arguments (champs du corps compris : `CreatePost("titre", 1)`), optionnels dans un dernier record (champ inconnu ou de mauvais type refusé au typage), connexion remplie par le runtime.
- Résultat typé d'après la réponse : record, table, tableau de valeurs en table à une colonne `Value`, objet non typé. Opération sans réponse : `true` (Studio : un booléen « vide », vrai pour `If`, mais `false` en texte, que le moteur ne sait pas représenter).
- Une opération qui écrit (méthode autre que GET) est réservée aux formules d'action.
- Appel refusé (réponse simulée `Error`, appel non simulé, erreur du service en direct) : erreur `ErrorKind.Network` avec son message.
- Réponse lue d'après le type de l'opération : champs absents vides, champs en trop ignorés ; image en data URI.

**Limites**
- Opérations à corps binaire (envoi d'une photo…) absentes.
- En direct, la connexion d'un connecteur d'action est la première active de l'environnement pour l'API, parmi celles accessibles au compte. En CI, un utilisateur d'application n'a pas de connexion OAuth.

## Fonctions

Implémentées par le runtime (les autres fonctions Power Fx : [Moteur Power Fx](#moteur-power-fx)).

| Fonction | Comportement |
|---|---|
| `Set`, `UpdateContext`, `Collect`, `ClearCollect`, `Patch`, `Filter` (plusieurs conditions) | état de l'app |
| `Select`, `Reset`, `SetProperty`, `SubmitForm`, `NewForm`, `EditForm`, `ViewForm`, `ResetForm` | contrôles |
| `Navigate`, `Back` | navigation |
| `Notify` | notification. Une écriture en échec non gérée dans une action est aussi notifiée, avec sa première erreur (« Erreur réseau lors de l'utilisation de la fonction Patch : [Projets pp] … ») ; les autres erreurs ne le sont pas |
| `Trace`, `Assert` | traces, assertions du cas |
| `Launch` | noté dans le rapport du cas (`Launches`) |
| `SaveData`, `LoadData`, `ClearData` | stockage en mémoire, vidé à chaque cas ; `LoadData` ajoute les lignes à la collection, erreur si rien n'est enregistré sous ce nom (sauf 3e argument vrai) |
| `GroupBy(T, c1…, g)` | une ligne par valeur distincte de `c1…`, ordre de première apparition ; `g` : table des autres colonnes. Colonnes en identifiants, noms d'affichage compris. Une colonne de `g` déjà dans `T` garde la valeur de `T` |
| `Ungroup(T, g)` | une ligne par ligne de `g` (groupe vide : aucune ligne) |
| `Remove`, `RemoveIf` | `Remove(T, ligne…)`, `Remove(T, table)`, `RemoveFlags.All` (toutes les copies, collections) ; `RemoveIf(T, conditions…)` |
| `UpdateIf(T, condition, changements, …)` | changements de la première condition vraie, évalués dans la ligne ; chaque ligne écrite, même après un échec ; erreurs de toutes les lignes |
| `Update(T, ancienne, nouvelle, RemoveFlags.All?)` | ligne remplacée en entier, colonnes absentes vides. Sur une table Dataverse, toujours rejetée comme dans Studio : colonne requise vide (propriétaire compris, `MissingRequired`) ; clé vide : requise, renseignée : `GeneratedValue` |
| `Errors(T, record?)` | erreurs des écritures en échec (`Patch`, `Collect`, `Update`, `UpdateIf`, `SubmitForm`) d'une table, gardées par ligne : un échec remplace les erreurs de sa ligne et ajoute les siennes (une par colonne ou ligne rejetée) ; une écriture réussie efface celles de sa ligne. Colonnes : `Record`, `Column` (nom Web API : `pptst_nom`, `_ownerid_value`), `Message`, `Error`. Toujours vide sur une collection. `Remove` d'une ligne introuvable : absent. `Revert` les efface |
| `Choices(T.Col)` | valeurs du choix |
| `Defaults(T)` | record de la forme de `T`, valeurs par défaut du `.msapr` (booléen, choix), vide sinon |
| `DataSourceInfo(T, info, Col)` | `DisplayName`, `Required`, `MaxLength`, `MinValue`, `MaxValue` d'après le `.msapr` ; permissions toujours vraies. `Required` : colonne exigée (`ApplicationRequired` ou `SystemRequired`, comme la clé et le propriétaire), sauf celles qu'on ne renseigne pas à la création (état) |
| `Validate(T, "colonne", valeur)`, `Validate(T, ligne, changements)` | vide si valide, sinon le message de Studio pour la première contrainte enfreinte : `Required` (« Le champ « pptst_nom » est obligatoire. » ; `""` est renseigné), `MaxLength`, `MinValue`, `MaxValue`. 2e forme : chaque colonne des changements. Colonne en texte et changements aux noms logiques ; colonne en identifiant et noms d'affichage refusés au typage. Toujours vide sur une collection |
| `Relate`, `Unrelate` | 1-N (`ligne.'Tâches pp'`) : le lookup de la ligne visée est mis à cette ligne, ou vidé (`Unrelate`, seulement s'il vise aujourd'hui la ligne de la relation). N-N (`ligne.'Contacts'`) : association par la source, sans effet ni erreur si déjà présente ou absente (voir Tables). Ligne visée introuvable : `NotFound`, rien de changé |
| `RecordInfo(ligne, info)` | toujours vrai sur une ligne Dataverse (aussi copiée dans une collection), faux sur un record vide, erreur hors Dataverse |
| `HashTags` | `#` suivi de lettres, chiffres, `_` ou symboles monétaires, dont au moins une lettre ou un chiffre |
| `Calendar.*`, `Clock.*` | dans la langue de l'évaluation, celle de `Text` et `Language` : en-US (défaut du moteur, quel que soit le système). `Clock.AmPm` et `AmPmShort` vides avec une horloge sur 24 heures |
| `Copy`, `Download`, `Print`, `Exit`, `RequestHide`, `Enable`, `Disable` | sans effet (signaux aux valeurs fixes) |
| `SetFocus(cible)` | la cible part dans le lot `focus`, le front y pose le focus. Sans effet, et sans erreur : galerie, contrôle hors tabulation (`TabIndex` négatif), contrôle d'un modèle de galerie visé hors de sa ligne, contrôle invisible ou d'un autre écran, contrôle moderne (pas de `TabIndex`, et Studio refuse déjà la formule). Deux appels dans la même action : le dernier gagne. `Navigate` ne déplace pas le focus, et le démarrage n'en pose aucun sans `SetFocus` |
| `Concurrent` | arguments évalués dans l'ordre |

**Limites** : `Validate` en forme record : contraintes vérifiées dans l'ordre des noms logiques des changements (Studio : ordre écrit, que le moteur ne garde pas) ; sur une ligne existante, Studio répond toujours « Le champ « Id » est obligatoire. » (colonne interne `{Attachments}`), pas le runtime.

## Test Studio

`OnTestCaseStart`, `OnTestCaseComplete` (son erreur fait échouer le cas), `OnTestSuiteComplete` (son erreur est signalée sur la suite) ; un cas sans étape est ignoré, comme dans Studio. Format des fichiers : [tests](tests.md).

## Rendu

Ce que le front React affiche ([frontend](frontend.md)). Toutes les valeurs viennent du runtime, résolues : une propriété à `null` ou absente prend le repli indiqué, sinon rien. Une valeur en erreur s'affiche `⚠ message` à la place du texte. Le look des classiques est approché ; plusieurs points sont relevés contre le player (échelle, `DisplayMode` et curseurs, icône, zone de notifications, suivi du redimensionnement).

### Écran et sous-fenêtre

- **Sous-fenêtre** : l'app s'affiche dans une sous-fenêtre de la page, redimensionnable (poignée, champs en px, presets d'appareils — les réglages sont au front : [layout](frontend/layout.md#appframe)). Elle part des dimensions de conception reçues dans `app`, et n'apparaît qu'à leur réception.
- **Fixe** : le canvas de conception est mis à l'échelle dans la sous-fenêtre, uniforme et centré si `maintainAspectRatio` (réduction sur le côté le plus contraignant, bandes horizontales gris foncé, environ `#505050` ; étiré sur chaque axe sinon) — comportement relevé dans le player. Le player ne recalcule pas l'échelle au redimensionnement de la fenêtre (relevé sans rechargement : l'écran garde sa largeur, les contrôles restent aux coins du canvas mis à l'échelle, pas à ceux de la fenêtre) ; notre sous-fenêtre de dev, redimensionnable, la recalcule — l'hôte est maître de la taille.
- **Réactif** : pas d'échelle, le canvas prend la taille de la sous-fenêtre ; elle part en `resize` à chaque changement, au plus un envoi par image (le player suit `App.Width` en continu pendant le geste), et de nouveau à chaque `app` reçu (runtime relancé). Le player compte en pixels physiques : `App.Width` y valait 2 × la largeur CSS − 1 sur la machine de relevé (rapport de 2, rendu interne, origine exacte non établie). La nôtre compte en pixels CSS, l'hôte rapporte la taille de la sous-fenêtre ; à la réception, `App.Width` égale donc la largeur CSS, l'affichage à l'échelle 1.
- **Sous `MinScreenWidth`/`MinScreenHeight`** : l'écran garde le minimum et le canvas défile, sans mise à l'échelle (Réactif comme Fixe) ; en Réactif, la taille rapportée perd l'épaisseur des barres affichées, comme `App.Width` au player (1385 = 1400 − 15). Le pixel de moins du player sans minimum (1400 pour une iframe de 1401) tient à son hôte, il n'est pas reproduit.
- **Écran** : `Fill` (`null` : blanc) ; `Width` et `Height` publiés, sinon toute la sous-fenêtre ; ce qui dépasse est rogné. `Size` et `Orientation` sont publiés, aucun rendu ne les regarde.
- **Bandeau** : connexion, écran courant, `busy`, `error` (détail dans la console).
- Limites : `ShowStatusBar` reçu mais pas rendu — aucune bande et aucun effet sur `App.Height` avec le réglage activé, dans le player de bureau (relevé) comme dans le player web en mode appareil téléphone (relevé en Réactif : `App.Height` = la fenêtre moins l'en-tête du player, réglage activé ou désactivé). Son effet éventuel est propre à l'application mobile native, non mesurable ici ; non relevé en Fixe, ni la position d'un contrôle en `Y = 0`. Les transitions d'écran (`ScreenTransition`) sont **ignorées** — ni le moteur ni le front ne les jouent, et le protocole ne les porte pas.

### Contrôles rendus

Communs : position et taille (`X`, `Y`, `Width`, `Height`, absolues dans le parent), `Visible` (faux : pas rendu), couleurs `#rrggbbaa`. `id` DOM : la cible du contrôle (`[instance/]nom[#ligne…]`).

| Type | Propriétés rendues | Limites |
|---|---|---|
| `Screen` | `Fill` ; nommé par son nom Power Apps (`aria-label`, sans rôle), `lang` si `ContentLanguage` | |
| `Label` | `Text`, texte, fond et bordure (ci-dessous), `Padding*`, `VerticalAlign`, `Wrap` (vrai par défaut), `AutoHeight` (hauteur du contenu, que `Height` vaut en formule : [hauteur automatique](#hauteur-automatique)), `Overflow` (`Scroll`) ; `Role` (`Heading1`…`Heading4` : balises `h1`…`h4`, sans effet sur la taille), `Live` (`Polite`/`Assertive` : `aria-live` et `aria-atomic`, `Off` : rien), `TabIndex` (à `-1` par défaut : hors tabulation ; atteignable, il prend `role="button"`) | |
| `Classic/Button` | `Text`, texte, fond et bordure (ci-dessous), `Padding*`, `Align`, `Tooltip` ; clic → `select` | |
| `Classic/TextInput` | `Text`, `HintText`, `Mode` (`MultiLine` : zone de texte), `Format` (`Password`), `MaxLength`, `Tooltip`, texte, fond et bordure, `Padding*` | |
| `Rectangle` | fond et bordure | |
| `Image` | `Image` (URL du média servie par l'hôte), `ImagePosition` (`Fit` contain, `Fill` cover, `Stretch` fill, `Center` sans échelle en `object-fit`, `Tile` en fond répété), `ApplyEXIFOrientation` (faux : `image-orientation: none`), `ImageRotation`, `FlipHorizontal`/`FlipVertical`, `Transparency` (sur l'image seule), fond, bordure, `Padding*`, `Tooltip`, focus et tabulation classiques ; mesures calculées par le moteur, relevées au player : `CalculateOriginalDimensions` faux (le défaut) → toutes à 0 sauf `EXIFOrientation` ; `OriginalWidth`/`Height` toujours orientées (EXIF 5–8 : largeur et hauteur échangées) ; `EXIFOrientation` 1 pour un PNG, 0 pour un JPEG sans EXIF, 1 si `ApplyEXIFOrientation` est faux ; `Displayed*`/`Offset*` d'après `ImagePosition` dans la boîte `Width` × `Height` (padding et bordure n'y entrent pas), sans arrondi, offsets négatifs quand l'image déborde (`Fill`, `Center`), 0 pour `Tile` ; avec une orientation EXIF, calculées sur l'orientation inverse de celle rendue (dimensions brutes si appliquée, orientées sinon), comme le player | mesures d'une URL externe pendant son téléchargement (attendu par le moteur ; au player : non relevé) ; `EXIFOrientation` de GIF, BMP et WebP supposée à 1 comme le PNG |
| `Classic/Icon` | `Icon`, `Color`, `Fill`, `Rotation`, `Padding*` | 27 des 180 icônes ont un équivalent Fluent, réduit à la taille de la boîte moins les marges, plus petit côté, centré (confirmé au relevé ; le glyphe classique garde environ 11 % de marge propre de chaque côté, non reproduit) ; les autres s'affichent par leur nom |
| `Form` / `FormViewer` | `Fill`, bordure ; disposition des cartes ([formulaires](#formulaires)), « Aucun élément à afficher » sans `Item` ; sans rôle ni nom accessible (relevé) | look du libellé « Aucun élément à afficher » non relevé |
| `DataTable` / `DataTableColumn` | en-tête (`Heading*`), texte (`Font`, `Size`, `FontWeight`, `Color`), `SelectedFill`/`SelectedColor`, `HoverFill`/`HoverColor`, `NoDataText`, bordure ; colonne : `FieldDisplayName`, `Text` par ligne, `Width`, `Visible` ([tables de données](#tables-de-données)) | voir [tables de données](#tables-de-données) |
| `ModernDataGrid` / `ModernDataGridColumn` | `Color`, `Size`, `Font`, `ShowHeaders`, `ShowSelector`, `SelectMultiple`, `Sortable` ; colonne : `FieldDisplayName`, `Text` ou `Value` par ligne (avec `Icon`), `Width`, `Visible` ([grille moderne](#grille-moderne)) | voir [grille moderne](#grille-moderne) |
| `DataCard` / `TypedDataCard` | `Fill`, bordure ; enfants placés par le moteur (X/Y relatifs), hauteur au contenu ([formulaires](#formulaires)) | les contrôles de la carte se rendent selon leur propre vue (`Classic/ComboBox` pas encore rendu) |
| `ModernButton` | `Text`, `Appearance` (Primary/Secondary/Outline/Subtle/Transparent), `Tooltip`, `DisplayMode` ; clic → `select` | `Icon`/`Layout` non rendus |
| `ModernTextInput` | `Text`, `Placeholder`, `Type` (SingleLine/Multiline/Password/Search), `MaxLength`, `TriggerOutput`, `DisplayMode` | |
| `ModernCheckbox` | `Checked`, `Label`, `DisplayMode` ; toggle → `input` + `change` | |
| `ModernToggle` | `Checked`, `Label`, `DisplayMode` ; toggle → `input` + `change` | |
| `ModernDropdown` | `Items` (table publiée), `ItemDisplayText` (par ligne, canal `texts` ; défaut `ThisItem.Value1`), `DisplayMode` ; libellé blank ou en erreur → option vide, sélectionnable, sans repli sur une colonne d'`Items` ; sélection → `pick` | Studio refuse à la compilation un défaut qui ne colle pas au schéma d'`Items` (`{Value:…}` sur un Dropdown) et les fonctions hors de son ensemble restreint (`Blank()`) ; ici la formule s'évalue et le libellé sort vide |
| `ModernCombobox` | `Items`, `ItemDisplayText` (défaut `ThisItem.Value1`), `SelectMultiple` (vrai par défaut), `InputTextPlaceholder`, `DisplayMode` ; sélection → `pick` ; en multiple, champ fermé : libellés joints par `, ` dans l'ordre d'`Items` (pas celui de la sélection, que garde `SelectedItems`), rognés par une ellipse ; ouvert : vide, placeholder | idem `ModernDropdown` ; le bouton ✕ d'effacement du player n'est pas rendu (Fluent ne le prend pas en multiple) |
| `ModernRadio` | `Items`, `ItemDisplayText` (défaut `ThisItem.Value`), `Layout` (Vertical/Horizontal), `DisplayMode` ; sélection → `pick` | idem `ModernDropdown` |
| `ModernSlider` | `Value`, `Min`, `Max`, `LayoutDirection`, `DisplayMode` ; chaque cran franchi (glissé, flèche, clic sur la piste) → `input` + `change`, comme le player | |
| `ModernText` | `Text`, `Color`, `Size`, `Align`, `Wrap` | |
| `ModernSpinner` | `Label` | |
| `ModernProgressBar` | `Value`, `Min`, `Max` (ratio calculé) | |
| `ModernBadge` | `Text` | |
| `ModernRating` | `Value`, `Max` ; changement → `input` + `change` | |
| `ModernTabList` | `Items`, `ItemDisplayText` (défaut `ThisItem.Value`), sélection → `pick` | idem `ModernDropdown` |
| `ModernIcon` | `Icon`, `Color`, `Fill`, `Rotation`, `Padding*` ; réutilise `CLASSIC_ICONS` | |
| `ModernNumberInput` | `Value`, `Min`, `Max`, `HintText`, `TriggerOutput`, `DisplayMode` ; saisie → `input` + `change` | champ effacé envoyé en `null` (`Blank`) et affiché vide, non en `0` |
| `ModernDatePicker` | `SelectedDate` (texte ISO), `Format` (`LongAbbreviated` par défaut : « samedi 15 mars 2025 »), `IsEditable` (faux par défaut : le clic ouvre le calendrier), `StartOfWeek`, `Placeholder`, `DisplayMode` ; DatePicker Fluent (`react-datepicker-compat`) à la locale du navigateur. Saisie : rien ne part pendant la frappe, la date part à Entrée (qui rouvre le calendrier) ou au blur → `input` + `change`, seulement si elle change ; formats jj/mm/aaaa, aaaa-mm-jj, séparateurs `/ . -` ou espace, mois en lettres, année sur 2 chiffres en 20xx, jours et mois qui débordent reportés (`31/02/2025` → 3 mars) ; texte refusé : date inchangée, texte restauré ; champ vidé → blank | une suite de chiffres sans séparateur (`15032025`) est refusée et son texte restauré, là où le player le garde ; `Short` et `YearMonth` mis en forme sans relevé |
| `ModernCard` | `Title` et `Subtitle` dans son `CardHeader`, `Description` dans le corps (couleurs et tailles de chacun), `Fill`, `BorderRadius`, `DropShadow`, `LayoutDirection` ; conteneur (`children`), `DisplayMode` | `Image` et `HeaderImage` de la carte non rendus |
| `ModernLink` | `Text`, `URL`, `Type` (Default/Subtle), `DisplayMode` | |
| `ModernInformationButton` | `Content` (tooltip), `DisplayMode` ; clic → `select` | pas de composant Fluent dédié, bouton subtil circulaire |
| `ModernAvatar` | `Name`, `Image`, `Appearance`, `Shape`, `Tooltip`, `DisplayMode` ; clic → `select` | |
| `Switch` (FluentV9) | alias de la vue de `ModernToggle` : `Checked`, `Label`, `DisplayMode` ; toggle → `input` + `change` | |
| `Header` | `Title`, `UserName` ou `UserEmail`, `Fill`, `FontColor`, `Font`, `TitleFontSize` | div flex, pas un composant Fluent ; `Logo`, `UserImage`, `IsLogoVisible`, `Style` et les marges non rendus |
| `Breadcrumb` | `Items` (table publiée), sélection → `pick` | |
| `Toolbar` | conteneur `role="toolbar"` avec ses `children` | `Items` non lu (le contrôle porte ses propres boutons d'outils, avec icône, infobulle et désactivation) |
| `InteractiveText` | `Text`, `FontColor`, `FontUnderline`, `Wrap` ; clic → `select` | |
| `SpinButton` | `Value`, `Min`, `Max`, `Step`, `DisplayMode` ; changement → `input` + `change` | |

- **Texte** : `Color`, `Font`, `Size`, `FontWeight` (`Lighter`, `Normal`, `Semibold`, `Bold`), `Italic`, `Underline`, `Strikethrough`, `Align`, `LineHeight`.
- **Fond et bordure** : `Fill`, `Color`, `BorderColor`, `BorderThickness`, `BorderStyle` (`None`, `Solid`, `Dashed`, `Dotted`), `Radius*`.
- **`DisplayMode`** (relevé dans le player) : `Disabled` : couleurs `Disabled*`, bordure rendue, contrôle inerte ; `View` : inerte, couleurs normales, bordure **non dessinée**, pas d'atténuation d'intensité. Le survol ne change rien dans ces deux modes. Un champ en `View` n'est pas `disabled`, seulement non éditable (`readOnly`), comme dans le player ; un bouton l'est dans les deux modes.
- **Tabulation, noms et langue** : `TabIndex` (classiques), `AccessibleLabel`, `ContentLanguage`, `Live` et `Role` du `Label`, et l'anneau de focus (`FocusedBorder*`) sont rendus sur tous les contrôles du tableau — règles et relevés : [#focus-et-noms-accessibles](#focus-et-noms-accessibles).
- **Curseurs** (relevés dans le player, console DevTools) : classiques — le bouton garde `pointer` dans les trois modes (son `<button>` natif `disabled` compris), le champ `text` en `Edit` et `default` en `View` et `Disabled`, le libellé `default` ; aucun `not-allowed`. Modernes (rendus) — `Disabled` : `not-allowed` sur le bouton, le champ texte et la liste déroulante, `default` sur la case à cocher, la bascule et le radio ; `View` : mêmes curseurs qu’`Edit` (le bouton garde `pointer` malgré `aria-disabled`, le champ `text`), seul le chevron de la liste disparaît — le front suit cette règle pour tous les modernes rendus (`interaction`, [frontend/rendering](frontend/rendering.md#vues)) ; le chevron retiré ne fait pas partie de ce qu'il rend, une liste en `View` s'ouvre donc encore et le choix y est refusé. Limites du relevé : ordre des modes supposé, descendants du contrôle lus tels quels ; le bouton interne du champ classique (effacement, liste) garde `pointer` dans les trois modes, non rendu.
- **États de survol et d'appui** : `HoverFill`, `HoverColor`, `HoverBorderColor`, `PressedFill`, `PressedColor`… sont publiés par le moteur et rendus par aucun contrôle. L'anneau de focus des classiques en revanche se rend ([#focus-et-noms-accessibles](#focus-et-noms-accessibles)) ; le player le dessine sur une surcouche toujours présente, à la taille publiée en pixels CSS **sans suivre l'échelle** de l'app (8 px posés sur un bouton rendu à 0,58 valent 8 px à l'écran) — ici l'anneau est dans la boîte et suit l'échelle, écart assumé.

### Focus et noms accessibles

Relevés au player publié le 09/11/2026 (app « Releve clavier », `0bff9c7a-2742-4376-9bbe-37f2cd75a42b`, solution `PpTestPush`, environnement « Développement », neuf écrans : tabulation basique, ordre avec doublons et valeurs extrêmes, galerie, étiquettes et annonces, anneau, modernes, `SetFocus` et arrivée de `Navigate`, composant avec galerie imbriquée). Les lettres entre parenthèses renvoient à ces questions : A tabulation des classiques, B galeries et composants, C modernes, D noms accessibles, E `Live` et `Role`, F anneau de focus, G `SetFocus` et navigation, H divers. Studio n'a servi qu'aux listes de propriétés (C1, E5) : **aucun comportement n'y a été mesuré**. Rendu comme relevé.

- **Tabulation des classiques** : `TabIndex` est publié par le moteur pour les contrôles classiques qui en ont. Le player ramène **toute valeur ≥ 0 à `tabindex="0"`** — les positifs ne réordonnent rien — et descend l'ordre de tabulation de l'**ordre du DOM**, donc de l'ordre des sources publié par le moteur. Une valeur négative (`-1` par défaut sur `Label`, `Gallery`, `Rectangle`, `Classic/Icon`, `Image`) donne `tabindex="-1"` : hors de la tabulation, atteignable à la souris. Rendu : 32767 et 99999 acceptés (à leur place de création), `-5` et `-7` sautés, `1.5` accepté ; changer la valeur à l'exécution (`Set`, `If(…)` sur la formule) change la suite **sans rechargement**.
- **Un libellé atteignable** (`TabIndex` ≥ 0) devient un `<div tabindex="0" role="button">` ; Entrée n'y joue rien (le player ne joue pas `OnSelect` du libellé au clavier).
- **Composants et galeries** : les contrôles d'une instance de composant suivent l'ordre de création, leurs `TabIndex` internes ne réordonnent rien ; idem ligne par ligne dans une galerie. La galerie défilante est `role="list"` (`aria-label` de l'`AccessibleLabel`), ses lignes `role="listitem"` avec `aria-posinset`, `aria-setsize` et un nom « Élément i », « . Sélectionné. » sur la ligne choisie — rendu comme relevé. Les **flèches ne changent pas** la sélection d'une galerie au clavier (ni Origine, ni Entrée hors d'un bouton de ligne) : rien à câbler, donc.
- **Modernes** : pas de `TabIndex` au catalogue, et rien dans le panneau de Studio — le front ne pose donc aucun `tabindex`, chaque composant Fluent règle son focus (tabster). `ModernRadio` compte deux arrêts (le groupe, puis l'option cochée), `ModernTabList`, `ModernRating` et `Toolbar` un seul ; le player laisse de plus un arrêt inerte (`data-tabster-dummy`) avant l'entrée de toolbar et en fin d'écran, que nous n'avons pas. Activation au clavier : Entrée sur un bouton, Espace sur case/bascule/Switch, flèche bas sur liste dérouante et combo, flèches sur radio, curseur, note, `SpinButton` et `ModernNumberInput`, flèche droite dans une `Toolbar`. **Dans un `ModernTabList`, les flèches déplacent le focus sans changer l'onglet actif** (défaut de Fluent, `selectTabOnFocus` à faux, comme le player) ; `ModernDatePicker` ouvre son calendrier au clic et à Entrée, Échap le ferme ; saisissable (`IsEditable`), Échap laisse le curseur dans le champ.
- **`Disabled` et `View`** : un bouton classique désactivé ou en `View` sort de la tabulation (son `disabled` natif suffit, comme au player) ; un moderne en `Disabled` sort, en `View` reste atteignable (champ en `readOnly`).
- **Noms accessibles** : `AccessibleLabel` devient `aria-label` sur l'élément interactif lui-même, classique et moderne ; il **prime sur le texte affiché**. Vide (le défaut) : aucun attribut posé, le nom vient alors du texte ou de l'indice — le player pose un `aria-label=""`, qui ne change pas le nom calculé. Une étiquette changée par formule suit sans rechargement. Pas d'`AccessibleLabel` au catalogue sur `Label`, `Classic/Button`, `Classic/CheckBox`, `Timer`, `Form`, `DataTable`, `GroupContainer`, `Header`, `InteractiveText` : leur nom vient de leur texte (le player pose d'ailleurs `title=""` sur ses boutons). Le `Tooltip` devient `title`, et n'entre pas dans le nom. Attention à la liste de choix classique : son nom se compose de l'étiquette puis de la valeur, « étiquette liste. un » — à rendre avec le contrôle.
- **Anneau de focus** : sur les classiques, `FocusedBorderThickness` en `FocusedBorderColor` (défaut : `Self.BorderColor`, donc la couleur de la bordure — un anneau vert sur un bord vert). Le navigateur n'en dessine pas (`outline: none`, comme la classe `no-focus-outline` du player) ; épaisseur 0 — le défaut d'un libellé et d'un rectangle — : aucun anneau. Les modernes gardent l'anneau Fluent (outline et `box-shadow` du thème), qu'aucune propriété ne modifie.
- **`ContentLanguage`** : `lang` sur l'écran et sur le contrôle quand il est rempli ; vide, rien (le player ne pose rien non plus, et `<html>` reste sans langue).
- **Raccourcis** : le player ne réserve que F5 (rechargement) ; Échap et `Ctrl`+`+`/`-` dans un champ focusé ne lui font pas perdre le focus. Rien à câbler côté front.
- **Limites** : l'écran du player est une `<iframe id="fullscreen-app-host" title="application">` et son focus sort de l'app après le dernier contrôle — notre sous-fenêtre de dev n'est pas une iframe, la suite de tabulation y rejoint la page hôte. **Non établi** : les noms calculés (panneau Accessibilité) n'ont été lus que sur un `Classic/TextInput`, pas sur un moderne ; l'ordre de focus d'un moderne désigné par un conteneur (`SetFocus` refusé par Studio) ; l'effet visuel du zoom `Ctrl`+`+`/`-` ; et tout comportement en aperçu de Studio.

### Conteneurs

- `GroupContainer` : le moteur place les enfants d'un conteneur auto (`AutoLayout`, modèle flexbox) ou en grille (`GridLayout`, modèle CSS grid) ; leurs `X`, `Y`, `Width`, `Height`, publiés comme lus en formule, valent la position calculée, relative au conteneur, padding compris (relevé). Auto : `LayoutDirection`, `LayoutJustifyContent` (dont `SpaceBetween`), `LayoutAlignItems`, `LayoutGap`, `LayoutWrap` (lignes serrées en haut), `Padding*` ; enfant : `FillPortions` (part de l'espace restant, au moins `LayoutMinWidth`/`Height`, au plus `LayoutMaxWidth`/`Height` s'ils sont posés), `AlignInContainer`. Parts arrondies à l'entier. Grille : `LayoutGridColumns`/`Rows` en pistes égales (au moins `LayoutGridColumnMinWidth`/`RowMinHeight`), placement `LayoutGridColumnStart`/`End`, `RowStart`/`End` (fin exclusive), sinon automatique ligne par ligne ; l'enfant remplit sa zone. Manuel : `X`, `Y` des enfants tels quels.
- Rendu comme au player : boîte visuelle (`Fill`, bordure, rayons, ombre `DropShadow.Light` relevée) qui rogne, div intérieur qui défile sur l'axe dont `LayoutOverflowX`/`Y` vaut `Scroll` (barre native) ; sans rôle, nom accessible ni arrêt de tabulation.
- **Limites** : un enfant masqué (`Visible` faux) sort du calcul (supposé, comme `display:none`) ; les ombres autres que `Light` et `None` ne sont pas rendues (non relevées) ; Studio met à jour les positions lues en formule avec un temps de retard, le moteur aussitôt.

### Galeries

- Rendu comme au player (relevé RELEVES-DOM « Gallery ») : lignes virtualisées (les visibles et une de chaque côté), au pas `TemplateHeight` (ou `TemplateWidth`) + `TemplatePadding`, la première à `TemplatePadding` du bord, larges de `TemplateWidth` ; barre de défilement native (masquée si `ShowScrollbar` est faux) ; `TemplateFill` par ligne ; aucun style de sélection. Hauteur flexible (variante `VariableHeight` ou `BrowseLayout_Flexible_*`, verticale) : chaque ligne au contenu mesuré par le front, décalages cumulés.
- Clic dans le vide d'une ligne : sélection, puis `OnSelect` de la galerie ; sur un contrôle de la ligne : sélection de sa ligne, puis son `OnSelect` seul (un libellé sans `OnSelect` ne fait que sélectionner). Entrée sur un bouton de ligne ne le joue pas, Espace oui (relevé).
- Accessibilité : `role="list"` nommée par `AccessibleLabel`, sinon « Galerie » ; lignes `listitem` avec `aria-posinset`, `aria-setsize` (le total) et le nom « Élément N », suivi de « . Sélectionné. » sur la ligne choisie ; les lignes ne sont pas des arrêts de tabulation, les contrôles le sont un par un.
- **Limites** : `ShowNavigation`, `WrapCount` et `Transition` non rendus ; le player rend parfois plus d'une ligne hors champ (galB : 5 lignes pour 2 visibles), nous une de chaque côté.

### Tables de données

- `DataTable` : ses colonnes (`DataTableColumn`) sont son modèle, évalué par ligne comme celui d'une galerie (`Text: =ThisItem.n`) ; `rows`, `selected`, `viewport` et clés par ligne comme une galerie ([protocole](protocol.md)). `Selected` : la première ligne au chargement, puis la ligne cliquée (relevé) ; mêmes règles qu'une galerie quand `Items` change.
- Défauts relevés : `HeadingFill` Primary, `HeadingColor` PrimaryForeground, `HeadingSize` et `Size` 13, `SelectedFill` Lighter70, `HoverFill` Lighter80 ; colonne : `Width` 198, `AutoWidth` vrai, `Order` −1.
- Rendu comme au player (relevé RELEVES-DOM) : `<table role="grid">`, en-tête sur `HeadingFill` en `HeadingColor`, filet de 1 px en `SelectedFill` entre en-têtes ; ligne sélectionnée sur `SelectedFill`, survolée sur `HoverFill`, les autres sans fond ; barres de défilement natives. Seule la ligne d'en-tête a `role="row"`, la sélection n'a pas d'`aria-selected` ; le clavier ne déplace ni la sélection ni un focus de cellule (comme au player).
- Une date en texte (cellule `Text: =ThisItem.d`, et toute propriété texte) s'écrit au format court de l'app : « 01/01/2026 » (relevé au player ; l'aperçu de Studio écrit « 1 janvier 2026 »). Date-heure : « 01/01/2026 08:30 » (supposé).
- **Limites** : hauteurs d'en-tête et de ligne (40), marges des cellules et `NoDataText` sans ligne non relevés ; `AutoWidth` et `Order` sans effet (colonnes à `Width`, ordre des sources ; au relevé la dernière colonne était rendue à 204 au lieu de 198) ; `IsHyperlink` et l'`OnSelect` de colonne non rendus ; texte de la ligne sélectionnée en `SelectedColor` (le player l'a rendu en `rgb(36,36,36)` pour un `SelectedColor` noir) ; toutes les lignes sont dans le DOM (pas de virtualisation).

### Grille moderne

- `ModernDataGrid` : ses colonnes (`ModernDataGridColumn`) sont son modèle, évalué par ligne comme celui d'une galerie (`Text: =ThisItem.t`, `Value: =ThisItem.n` pour `Number`) ; `rows`, `selected`, `viewport` et clés par ligne comme une galerie ([protocole](protocol.md)). Les cellules ne se remplissent que si les colonnes ont une formule et un `FieldVariantName` réel (`numberColumn`…) : un YAML collé avec les jetons de modèle (`%QUALIFIED_DATACARD_FIELD_VALUE.ID%`) donne des cellules vides, comme au player.
- Sélection : rien de coché ni sélectionné au chargement (`Selected` et `SelectedItems` blank). Chaque case coche sa ligne (choix multiple par défaut) ; `Selected` est la dernière ligne cochée, `SelectedItems` les lignes cochées dans l'ordre des coches ; `OnChange` à chaque changement de la sélection. La case de l'en-tête coche ou décoche toutes les lignes chargées, intermédiaire quand une partie l'est. Comme une galerie, la sélection suit l'enregistrement.
- Tri : un clic sur un en-tête trie sur le champ `FieldName` de la colonne (ascendant, puis alterné), `aria-sort` sur l'en-tête, flèche Fluent ; le moteur applique l'ordre (`rows`, `AllItems` gardent celui d'`Items`).
- Rendu : Fluent (`fui-Table`, `role="grid"`), colonnes dans l'ordre **inverse** du YAML (relevé), largeur `Width` (150), case de sélection par ligne et case « tout » dans l'en-tête (cellules `role="gridcell"`), ligne cochée `aria-selected` et mise en avant par Fluent, défilement natif, lignes virtualisées comme au player (relevé : une dizaine dans le DOM) : les visibles et 5 de chaque côté, le reste en espaceur à 44 px la ligne (`aria-rowcount`, `aria-rowindex`).
- **Limites** : [NOUVEAUX-RELEVES](../NOUVEAUX-RELEVES.md#grille-moderne) — hauteurs (44), clic sur une ligne, second clic de tri, ordre de `SelectedItems`, colonnes `Boolean`/`Button`/`Image`/`Url` (rendues par leur `Text`/`Value`), `Searchable`, `ShowAIRowSummary`, fond des lignes cochées (jaune au relevé).

### Hauteur automatique

- `AutoHeight` vrai : le contrôle se rend à la hauteur de son contenu, et `Height` lue en formule vaut cette hauteur rendue, arrondie à l'entier, comme au player (relevé `galF` : libellé de 2 lignes de 20,8 px, `Size` 13 en points × `LineHeight` 1,2, plus 10 de `Padding*` → 52). Le moteur ne mesure pas le texte : le front lui rapporte la hauteur rendue ([protocole](protocol.md#ce-que-lui-doit-faire)), une par ligne dans une galerie.
- **Limites** : rendu sur `Label` seulement (`HtmlViewer`, `ModernText`, `ModernLink`, `InteractiveText` ont la propriété, non rendue) ; `Height` vaut la déclarée tant que rien n'est rapporté (premier rendu, ligne de galerie hors de la fenêtre, contrôle d'un autre écran), puis la dernière hauteur rapportée, un aller-retour après le rendu ; un enfant de conteneur auto ou grille garde la position calculée par le conteneur, la hauteur rendue n'y entre que comme taille déclarée (non relevé).

### Instances de composants

- Instance (`CanvasComponent`) : conteneur à ses `X`, `Y`, `Width`, `Height`, contenu rogné ; ses contrôles viennent de la définition (`screen.components`), valeurs préfixées par l'instance (`cmpA/lblValeur.Text`).
- Composants de bibliothèque : comme les locaux.

### Interaction

- **Clic** : `select` de la cible ; aucun effet avant la réponse du runtime.
- **Saisie** : `input` au rythme de `DelayOutput` (classique) ou de `TriggerOutput` (moderne), `change` à la sortie du champ et, en classique, à Entrée — la table des rythmes est dans le contrat : [protocole](protocol.md#ce-que-lui-doit-faire). Le champ garde sa valeur locale tant qu’une réponse ne couvre pas son dernier envoi ; une valeur changée par l’app (`Reset`, `Default`) la remplace ensuite. Le brouillon est abandonné quand le runtime renvoie un écran (reconnexion : plus rien n’attend de réponse).
- **Sélection de liste** : `pick` avec les identités des lignes choisies (dropdown, combobox, radio).
- **Focus** : le clavier suit les règles relevées ci-dessus ([#focus-et-noms-accessibles](#focus-et-noms-accessibles)) ; `SetFocus` arrive au front par le champ `focus` du lot ([protocole](protocol.md#messages-du-runtime)).

### Connexion

- Reconnexion toutes les secondes après une coupure ; le runtime renvoie alors tout l'écran.
- Un événement émis hors connexion est perdu (avertissement dans la console).

### Non rendu

`Timer` (ses propriétés arrivent pourtant), autres classiques, images de l’app : emprise annotée `nom · type`, comme un type inconnu (`null`). Ordre de prise en charge : [ROADMAP](../ROADMAP.md#frontend-à-rendre).

## Moteur Power Fx

Fonctions et sémantique du moteur open source (`Microsoft.PowerFx` 1.8.1), sans réimplémentation : `IsMatch`, `Match`, `MatchAll`, `JSON`, `ParseJSON`, `Distinct`, formules, texte, dates, tables, `Patch` et `Collect` sur collections, etc. Les fonctions que le moteur n'implémente pas sont les fonctions canvas ci-dessus (effets sur l'environnement) ; le rendu des contrôles est le [frontend](frontend.md) ([rendu](#rendu)). Le moteur refuse aussi `DType.Image` comme type de variable globale (`UnsupportedType`) : les noms des médias de l'app sont déclarés en texte, et c'est le type de la propriété qui dit si une valeur désigne un média.

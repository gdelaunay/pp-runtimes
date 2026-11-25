// Modèle d'une canvas app chargée (Loading/AppLoader) : éléments et leurs formules, sources de données, enums.
// Types de propriétés : noms du catalogue (Text, Number, Boolean, Color, Enum:<nom>, Record, Table…) ; types de colonnes :
// ColumnType ; convertis en types Power Fx par Typing/Types.
namespace PpCanvas.Model;

// Screens : écrans dans l'ordre de Studio, le premier est l'écran de départ à défaut de App.StartScreen.
// Enums : valeurs des enums du catalogue. Layout : réglages d'affichage du .msapr (AppLayout). Media : images de l'app.
sealed record CanvasApp(
    IReadOnlyList<Element> Elements,
    IReadOnlyList<string> Screens,
    AppData Data,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Enums,
    AppLayout Layout,
    IReadOnlyList<Media> Media,
    // Gestion des erreurs au niveau des formules (AppPreviewFlagsMap.errorhandling de Properties.json), active par défaut
    // comme dans une app neuve ; désactivée, une fonction en échec notifie son erreur et rend blank (ReadNFC)
    bool ErrorHandling = true);

// Média image de l'app (References/Resources.json du .msapr, Content « Image ») : nom dans les formules, type de contenu
// d'après l'extension, octets du fichier de l'archive. Content null : ressource sans fichier dans l'archive. Uri : le chemin
// d'une ressource d'exemple du player (ResourceKind « Uri », comme SampleImage : « /ctrllib/image/images/SampleImage.svg »).
// Le moteur les expose ; l'hôte sert les octets et leur donne une URL (RunContext.MediaUrl, SampleUrl).
sealed record Media(string Name, string ContentType, byte[]? Content, string? Uri = null);

// Layout de l'app (msapp/Properties.json du .msapr, correspondance Studio : pp-toolkit reference/app-settings.md).
// Responsive : disposition Réactive, les dimensions de l'app suivent la fenêtre de l'hôte ; sinon Fixe, ce sont les dimensions
// de conception (Width, Height) qui comptent et l'hôte met à l'échelle. MaintainAspectRatio : letterbox à l'échelle.
// ShowStatusBar : zone de notifications de l'appareil au-dessus du canvas. Orientation et LockOrientation ne sont pas lues :
// Studio permute Width et Height selon l'orientation, et le verrouillage regarde l'appareil, pas le rendu.
// Name : nom d'affichage de l'app (Properties.json, « Name »), publié avec le layout pour le bandeau et le titre de l'hôte.
// Screens : règles des écrans selon le type d'app (ScreenRules).
// Défauts : app neuve en Fixe, téléphone portrait (sans .msapr, ou sans clés).
sealed record AppLayout(bool Responsive, double Width, double Height, bool MaintainAspectRatio, bool ShowStatusBar, ScreenRules Screens, string? Name = null)
{
    public static readonly AppLayout Default = new(false, 640, 1136, true, false, ScreenRules.ByAppType(null));
}

// Minima d'écran et seuils de taille que Studio pose selon le type d'app (DocumentAppType), relevés des contrôles publiés des
// exports. Ils deviennent les défauts d'App.MinScreenWidth/Height et App.SizeBreakpoints (AppLoader.ApplyAppDefaults), que
// lisent les formules par défaut des écrans.
sealed record ScreenRules(double MinWidth, double MinHeight, IReadOnlyList<double> SizeBreakpoints)
{
    // Téléphone : valeurs doublées, comme ses coordonnées (doc Microsoft). Web : celles de la tablette (relevé). Type absent ou
    // inconnu : téléphone, le défaut d'une app neuve
    public static ScreenRules ByAppType(string? appType) => appType switch
    {
        "DesktopOrTablet" or "Web" => new(320, 320, [600, 900, 1200]),
        _ => new(640, 640, [1200, 1800, 2400]),
    };
}

enum ElementKind { App, Screen, Component, Control }

// App, écran, définition de composant ou contrôle.
// Control : type du catalogue, CanvasComponent pour une instance de composant, null pour un type inconnu (opaque).
// Screen : écran (ou définition de composant) qui contient l'élément, lui-même pour un écran ; null pour l'App.
// ItemScope : galerie ou formulaire dont la ligne est en portée (ThisItem). Items : propriété qui fournit ses lignes.
// Props : propriétés lisibles (entrées et sorties) et leur type. Defaults : formules par défaut des propriétés sans formule
// (catalogue ; instance de composant : Default des entrées et des fonctions de l'instance). Functions : fonctions d'un
// composant (Comp.Fn(x)). Component : définition d'une instance de composant. OuterScope : galerie imbriquée, portée de
// ses Items (galerie ou formulaire qui l'englobe). Variant : variante du contrôle dans le YAML (disposition d'un conteneur).
sealed record Element(
    string Name,
    ElementKind Kind,
    string? Control,
    string? Parent,
    string? Screen,
    string? ItemScope,
    string? Items,
    IReadOnlyDictionary<string, string> Props,
    IReadOnlyDictionary<string, Formula> Formulas,
    IReadOnlyDictionary<string, string> Defaults,
    IReadOnlyDictionary<string, ComponentFunction> Functions,
    string? Component = null,
    string? OuterScope = null,
    string? Variant = null,
    string? MetadataKey = null)
{
    // Nom dans les formules
    public string Symbol => Kind == ElementKind.App ? "App" : Name;

    // Galerie, ou table de données (DataTable, DataGrid, ModernDataGrid, Table : ses colonnes sont son modèle, répété par ligne),
    // ou contrôle à modèle de ligne sans enfant YAML (ModernAvatarGroup, ModernCardGallery : leurs formules Item*/Title… en
    // ThisItem.* sont le modèle, évalué par ligne)
    public bool IsGallery => Control is "Gallery" or "DataTable" or "DataGrid" or "ModernDataGrid" or "ModernAvatarGroup" or "ModernCardGallery" or "Table";
}

// Formule d'une propriété, sans le '=' initial. Behavior : propriété d'action (OnSelect…).
// Params : paramètres en portée (corps d'une fonction de composant).
sealed record Formula(string Text, bool Behavior, IReadOnlyDictionary<string, string>? Params = null);

enum FunctionScope { All, Definition, Instance }

// Fonction d'un composant : type de retour et paramètres, tous obligatoires. Behavior : action ou événement (appel réservé
// aux propriétés d'action). Scope : appelable sur la définition, les instances ou les deux.
sealed record ComponentFunction(string Returns, IReadOnlyList<Parameter> Params, bool Behavior, FunctionScope Scope);

sealed record Parameter(string Name, string Type);

// Sources de données de l'app, connecteurs et choix Dataverse (nom dans les formules → libellés) ; OptionValues : valeur
// Dataverse → libellé, par choix ; BooleanOptionSets : choix Oui/Non
sealed record AppData(
    IReadOnlyList<DataSource> Sources,
    IReadOnlyList<Connector> Connectors,
    IReadOnlyDictionary<string, IReadOnlyList<string>> OptionSets,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> OptionValues,
    IReadOnlySet<string> BooleanOptionSets,
    IReadOnlyList<ModernTheme> Themes,
    // Données d'exemple de l'app (StaticDataSourceInfo de References/DataSources.json) : lignes par nom de source, que le
    // runtime ranges dans la table quand le contexte n'en porte pas (les données de test passent d'abord)
    IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>? Sample = null,
    // Limite de lignes de données (réglage de l'app, Properties.json : DefaultConnectedDataSourceMaxGetRowsCount, 1 à 10 000) :
    // lignes d'une lecture non déléguée
    int RowLimit = 500)
{
    public static readonly AppData Empty = new([], [], new Dictionary<string, IReadOnlyList<string>>(),
        new Dictionary<string, IReadOnlyDictionary<string, string>>(), new HashSet<string>(), [],
        new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>());
}

// Thème moderne (References/ModernThemes.json) : la clé de la rampe de marque avec la torsion et le dynamisme qu'Studio
// écrit à côté, le verrou de la couleur principale, la police (liste CSS) et les teintes retouchées à la main dans le
// dialogue (ColorOverrides : 16 cases alignées sur les indices 10…160, vides quand la teinte vient du calcul). Une entrée
// sans clé est un thème que l'archive ne décrit pas : PowerAppsTheme (rampe statique de Fluent) ou un thème prédéfini du
// produit (RedTheme), dont le moteur n'a que le nom.
// Torsion et dynamisme vont de −100 à 100 dans Studio (les curseurs du Designer de Fluent s'arrêtent à ±50).
sealed record ModernTheme(string Name, string? Key = null, double HueTorsion = 0, double Vibrancy = 0, bool PrimaryLocked = false,
    string? Font = null, IReadOnlyList<string?>? Overrides = null);

// Table typée (Columns) : Dataverse, ou liste d'un connecteur tabulaire (Tabular : SharePoint) ; sinon source opaque (Excel,
// thème… : Columns null). PrimaryKey et PrimaryName : noms logiques de la clé (GUID dans Dataverse, nombre dans SharePoint) et
// du nom principal ; EntitySet : nom du jeu d'entités Dataverse
sealed record DataSource(string Name, string? LogicalName, IReadOnlyList<Column>? Columns,
    string? PrimaryKey = null, string? PrimaryName = null, string? EntitySet = null, Tabular? Tabular = null);

// Table d'un connecteur tabulaire (Loading/Cdp : liste SharePoint, table SQL Server, tableau Excel) : API (shared_sql…), jeu de
// données (site, serveur et base, fichier) et table, adresse au protocole des connecteurs tabulaires (BaseUrl : / ou /v2 ;
// Encode : jeu de données encodé deux fois ; KeyQuery : colonne clé d'un tableau Excel, pkColumn=…), Connection : connexion
// de l'app (référence de son .msapr). Délégation, d'après les capacités que Studio enregistre : Functions, fonctions de filtre
// de la source (eq, startswith, and…) ; Filters, celles de chaque colonne filtrable (sum, average… : agrégats) ; Sortable,
// colonnes triables
sealed record Tabular(string Api, string Dataset, string Table, IReadOnlySet<string> Functions,
    IReadOnlyDictionary<string, IReadOnlySet<string>> Filters, IReadOnlySet<string> Sortable,
    string BaseUrl = "/", bool Encode = false, string? KeyQuery = null, string? Connection = null);

// Untyped : type inconnu du moteur (colonne opaque). Relation : 1-N ; ManyToMany : N-N (Column.NtoN). Attachments : pièces
// jointes d'une ligne (Dataverse : notes avec document, colonne {Attachments})
enum ColumnType { Text, Number, Boolean, DateTime, Date, Guid, Image, File, Untyped, Lookup, Relation, ManyToMany, Choice, Choices, Record, Table, Attachments }

// Type : DateTime (Unzoned : sans fuseau, date-heure SQL Server), Lookup et Relation (Targets : tables liées), Choice et
// Choices (OptionSet : nom du choix), Record et Table (Fields : ses champs, ceux d'une ligne pour Table ; choix, personne,
// image, recherche de SharePoint ; choix et personnes multiples).
// Logical : nom logique d'un lookup (Name : sa propriété de navigation).
// Required, MaxLength, MinValue, MaxValue : contraintes (DataSourceInfo, Validate, rejet à l'écriture) ; Required : colonne
// exigée (ApplicationRequired ou SystemRequired, comme la clé et le propriétaire), sauf celles qu'on ne renseigne pas à la
// création (état), vérifié dans Power Apps. Integer : nombre entier (moyenne tronquée par Dataverse). Default : valeur par défaut
// (Defaults), booléen ou libellé d'un choix. Referencing : nom logique du lookup visé par une relation 1-N
// (ReferencingAttribute du .msapr). Navigation : propriété de navigation d'un lookup dans la Web API (@odata.bind).
// ReadOnly : remplie par la source, jamais écrite (ID, Created… de SharePoint)
// Values : choix d'une colonne de liste SharePoint, lus par le connecteur (id de son GetEntityValues)
sealed record Column(string Name, string? Display, ColumnType Type,IReadOnlyList<string>? Targets = null, string? OptionSet = null,
    string? Logical = null, bool Required = false, double? MaxLength = null, double? MinValue = null, double? MaxValue = null,
    bool Integer = false, bool Unzoned = false, object? Default = null,
    string? Referencing = null, string? Navigation = null, IReadOnlyList<Column>? Fields = null, bool ReadOnly = false,
    ManyToMany? NtoN = null, string? Values = null)
{
    // Noms sous lesquels la colonne est désignée : formules, nom logique, nom d'affichage
    public IEnumerable<string> Names => new[] { Name, Logical, Display }.OfType<string>();
}

// Relation N-N (ManyToManyRelationships du .msapr) : porte une colonne de relation (ColumnType.ManyToMany) de CHAQUE côté, là où
// « Relation » (1-N) ne porte le nom que du côté référencé. Referencing n'est pas détourné : il reste propre au lookup 1-N.
// Intersect : table d'intersection, clé canonique du rapport (identique des deux côtés, partagée par le suivi des associations).
// ThisIsEntity1 : la table de la colonne est-elle Entity1 du rapport ? (dit le sens de la paire dans l'intersection).
// OtherNavigation : propriété de navigation de l'autre côté (celle de Targets[0]) ; celle de ce côté est le Name de la colonne.
sealed record ManyToMany(string Intersect, bool ThisIsEntity1, string OtherNavigation);

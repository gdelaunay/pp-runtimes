// Ce que Studio ajoute au moteur open source : fonctions canvas (Navigate, Notify, Choices…), enums globaux,
// objets Host et signaux. À l'exécution, les appels sont confiés à l'ICanvasHost du RuntimeConfig (Execution/Runtime).
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.App.ErrorContainers;
using Microsoft.PowerFx.Core.Errors;
using Microsoft.PowerFx.Core.Functions;
using Microsoft.PowerFx.Core.Localization;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Core.Utils;
using Microsoft.PowerFx.Functions;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;

namespace PpCanvas.Typing;

// Exécution des fonctions canvas : fournie par le runtime (service du RuntimeConfig)
interface ICanvasHost
{
    Task<FormulaValue> InvokeAsync(string name, IReadOnlyList<FormulaValue> args, FormulaType returnType);
}

static class CanvasLibrary
{
    enum Ret { Bool, Text, Untyped, UntypedTable, UserRecord, RowOfArg0, ChoicesOfArg0, SameAsArg0, SameAsArg1, ErrorsOfArg0, InfoOfArg1 }

    // Nom, arité min et max (-1 : illimitée), retour, fonction de comportement, arguments attendus.
    // Arguments, un caractère par position (le dernier vaut pour les suivants) :
    //   C contrôle ou écran, R record, T table, M table modifiée par la fonction (1er argument),
    //   S valeur simple (texte, nombre, booléen, date, enum : pas de record ni de table), B booléen,
    //   L condition ou valeur évaluée par ligne de la table du 1er argument (comme Filter), * non vérifié
    static readonly (string Name, int Min, int Max, Ret Ret, bool Behavior, string Args)[] Functions =
    [
        ("Back", 0, 2, Ret.Bool, true, "S"),
        ("Navigate", 1, 3, Ret.Bool, true, "CSR"),
        ("Notify", 1, 3, Ret.Bool, true, "S"),
        ("Launch", 1, -1, Ret.Bool, true, "S*"),
        ("Reset", 1, 1, Ret.Bool, true, "C"),
        ("Select", 1, 3, Ret.Bool, true, "C*"),
        ("SetFocus", 1, 1, Ret.Bool, true, "C"),
        ("SubmitForm", 1, 1, Ret.Bool, true, "C"),
        ("ResetForm", 1, 1, Ret.Bool, true, "C"),
        ("NewForm", 1, 1, Ret.Bool, true, "C"),
        ("EditForm", 1, 1, Ret.Bool, true, "C"),
        ("ViewForm", 1, 1, Ret.Bool, true, "C"),
        ("Exit", 0, 1, Ret.Bool, true, "S"),
        ("Download", 1, 1, Ret.Bool, true, "S"),
        ("Copy", 1, 1, Ret.Bool, true, "S"),
        ("LoadData", 2, 3, Ret.Bool, true, "TS"),
        ("SaveData", 2, 2, Ret.Bool, true, "TS"),
        ("ClearData", 0, 1, Ret.Bool, true, "S"),
        ("Revert", 1, 2, Ret.Bool, true, "TR"),
        ("UpdateContext", 1, 1, Ret.Bool, true, "R"),
        ("Print", 0, 0, Ret.Bool, true, "*"),
        ("Concurrent", 1, -1, Ret.Bool, true, "*"),
        ("Disable", 1, 1, Ret.Bool, true, "S"),
        ("Enable", 1, 1, Ret.Bool, true, "S"),
        // Renvoient la table modifiée (doc Microsoft). Remove remplace celui du moteur
        ("Remove", 2, -1, Ret.SameAsArg0, true, "M*"),
        ("RemoveIf", 2, -1, Ret.SameAsArg0, true, "ML"),
        ("UpdateIf", 3, -1, Ret.SameAsArg0, true, "ML"),
        ("Update", 3, 4, Ret.SameAsArg0, true, "MRRS"),
        ("Relate", 2, 2, Ret.Bool, true, "TR"),
        ("Unrelate", 2, 2, Ret.Bool, true, "TR"),
        ("RequestHide", 0, 0, Ret.Bool, true, "*"),
        ("Param", 1, 1, Ret.Text, false, "S"),
        ("User", 0, 0, Ret.UserRecord, false, "*"),
        ("Errors", 1, 2, Ret.ErrorsOfArg0, false, "TR"),
        // Colonne par son nom, dans la portée de la table (Studio 3.24042+ : DataSourceInfo(T, DataSourceInfo.MaxLength, Nom))
        ("DataSourceInfo", 2, 3, Ret.InfoOfArg1, false, "TSL"),
        ("RecordInfo", 2, 2, Ret.Bool, false, "RS"),
        ("Validate", 1, 3, Ret.Text, false, "T*"),
        ("Choices", 1, 2, Ret.ChoicesOfArg0, false, "*"),
        ("Defaults", 1, 1, Ret.RowOfArg0, false, "T"),
        ("GroupBy", 3, -1, Ret.UntypedTable, false, "T*"),
        ("Ungroup", 2, 2, Ret.UntypedTable, false, "T*"),
        ("PDF", 1, 2, Ret.Untyped, false, "C*"),
        // Test Studio (doc Microsoft : Assert, SetProperty, Trace)
        ("Assert", 1, 2, Ret.Bool, true, "BS"),
        ("SetProperty", 2, 2, Ret.Bool, true, "*"),
        ("Trace", 1, 4, Ret.Bool, true, "SSR*"),
    ];

    // Enums propres aux canvas absents du catalogue des contrôles (ceux du moteur, comme Color, sont déjà connus)
    public static readonly Dictionary<string, string[]> Enums = new()
    {
        ["ScreenTransition"] = ["Cover", "CoverRight", "Fade", "None", "UnCover", "UnCoverRight"],
        ["NotificationType"] = ["Error", "Information", "Success", "Warning"],
        ["DataSourceInfo"] = ["AllowedValues", "CreatePermission", "DeletePermission", "DisplayName", "EditPermission", "MaxLength", "MaxValue", "MinValue", "ReadPermission", "Required"],
        ["RecordInfo"] = ["DeletePermission", "EditPermission", "ReadPermission"],
        ["ScreenSize"] = ["Small", "Medium", "Large", "ExtraLarge"],
        ["FormMode"] = ["Edit", "New", "View"],
        ["DisplayMode"] = ["Disabled", "Edit", "View"],
        ["LaunchTarget"] = ["New", "Replace"],
        ["SelectedState"] = ["Edit", "New", "View"],
        ["RemoveFlags"] = ["All", "First"],
        ["Direction"] = ["End", "Start"],
        ["TextFormat"] = ["Number", "Text"],
        ["Zoom"] = ["None"],
        ["TraceSeverity"] = ["Information", "Warning", "Error", "Critical"],
        ["TraceOptions"] = ["None", "IgnoreUnsupportedTypes"],
    };

    public static void AddFunctions(PowerFxConfig config, Engine engine)
    {
        // Remove du moteur : refuse une table de lignes et RemoveFlags.All (doc Microsoft : Remove)
        config.SymbolTable.RemoveFunction("Remove");
        var known = new HashSet<string>(engine.SupportedFunctions.FunctionNames);
        known.UnionWith(new RecalcEngine(config).GetAllFunctionNames());
        foreach (var f in Functions.Where(f => !known.Contains(f.Name)))
            config.AddFunction(new CanvasFunction(f.Name, f.Min, f.Max, f.Ret, f.Behavior, f.Args));
    }

    // Fonctions du runtime seulement, cibles des réécritures d'Execution/FormulaRewriter : __Set("v", valeur) (Set aux règles
    // de Studio), __Track("T", Patch(T, …)) (erreurs d'écriture notées pour Errors(T), valeur renvoyée telle quelle)
    public static void AddRuntimeFunctions(PowerFxConfig config)
    {
        config.AddFunction(new CanvasFunction("__Set", 2, 2, Ret.Bool, true, "S*"));
        config.AddFunction(new CanvasFunction("__Track", 2, 2, Ret.SameAsArg1, true, "S*"));
    }

    public static readonly RecordType UserRecord = RecordType.Empty()
        .Add("FullName", FormulaType.String).Add("Email", FormulaType.String)
        .Add("Image", FormulaType.String).Add("EntraObjectId", FormulaType.Guid);

    // Objets globaux : signaux et Host. App est construit depuis le catalogue (propriétés de l'App), ScreenSize en plus.
    public static void AddGlobals(SymbolTable symbols)
    {
        symbols.AddVariable("Location", RecordType.Empty().Add("Latitude", FormulaType.Number).Add("Longitude", FormulaType.Number).Add("Altitude", FormulaType.Number));
        symbols.AddVariable("Connection", RecordType.Empty().Add("Connected", FormulaType.Boolean).Add("Metered", FormulaType.Boolean));
        symbols.AddVariable("Acceleration", RecordType.Empty().Add("X", FormulaType.Number).Add("Y", FormulaType.Number).Add("Z", FormulaType.Number));
        symbols.AddVariable("Compass", RecordType.Empty().Add("Heading", FormulaType.Number));
        symbols.AddVariable("Host", RecordType.Empty().Add("BrowserUserAgent", FormulaType.String).Add("OSType", FormulaType.String)
            .Add("SessionID", FormulaType.String).Add("TenantID", FormulaType.String).Add("OfflineEnabled", FormulaType.Boolean));
    }

    sealed class CanvasFunction : BuiltinFunction, IFunctionInvoker
    {
        readonly Ret _ret;
        readonly bool _behavior;
        readonly string _args;

        public CanvasFunction(string name, int min, int max, Ret ret, bool behavior, string args)
            : base(name, (_) => name, behavior ? FunctionCategories.Behavior : FunctionCategories.Information, StaticType(ret),
                args.Contains('L') ? -2 : 0, min, max < 0 ? int.MaxValue : max, args.Contains('L') ? [DType.EmptyTable] : [])
        {
            _ret = ret;
            _behavior = behavior;
            _args = args;
            // Arguments évalués par ligne : les colonnes de la table du 1er argument sont en portée
            if (args.Contains('L'))
                ScopeInfo = new FunctionScopeInfo(this, usesAllFieldsInScope: true, supportsAsyncLambdas: true, acceptsLiteralPredicates: false);
        }

        public override bool IsSelfContained => !_behavior;

        // Table modifiée : le moteur la passe comme à Patch (copie à l'écriture si elle est partagée)
        public override bool MutatesArg(int argNum, TexlNode arg) => argNum == 0 && _args[0] == 'M';

        // __Track reçoit l'erreur de l'écriture au lieu de la propager sans être appelée
        public override bool IsStrict => Name != "__Track";

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures() { yield break; }

        // Arguments évalués par ligne (L) : liés à la portée de l'appel, comme les lambdas des fonctions du moteur ; le runtime
        // leur donne la ligne (Execution/Runtime.Tables : InRow)
        public Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel) =>
            info.FunctionServices?.GetService(typeof(ICanvasHost)) is ICanvasHost host
                ? host.InvokeAsync(Name, [.. info.Args.Select(a => a is LambdaFormulaValue l ? new LambdaFormulaValue(l.IRContext, l._tree, l._runner, info.Context) : a)], info.ReturnType)
                : Task.FromResult<FormulaValue>(FormulaValue.NewError(new ExpressionError { Message = $"{Name} : pas de runtime", Kind = ErrorKind.NotSupported }, info.ReturnType));

        static DType StaticType(Ret ret) => ret switch
        {
            Ret.Bool => DType.Boolean,
            Ret.Text => DType.String,
            Ret.UntypedTable => DType.CreateTable(new TypedName(DType.UntypedObject, new DName("Value"))),
            Ret.UserRecord => UserRecord._type,
            _ => DType.UntypedObject,
        };

        char Expected(int i) => _args[Math.Min(i, _args.Length - 1)];

        static bool Loose(DType t) => t.IsError || t.Kind is DKind.UntypedObject or DKind.Deferred or DKind.Unknown or DKind.ObjNull;

        static bool Fits(char expected, DType t) => Loose(t) || expected switch
        {
            'C' or 'R' => t.IsRecord,
            'T' or 'M' => t.IsTable,
            'S' => !t.IsRecord && !t.IsTable,
            'B' => t.Kind == DKind.Boolean,
            _ => true,
        };

        // Contrôle, record, table ou valeur simple selon la position (Navigate("Ecran2"), Reset(5), Notify(lblX) refusés par Studio) ;
        // type de retour selon le premier argument
        public override bool CheckTypes(CheckTypesContext context, TexlNode[] args, DType[] argTypes, IErrorContainer errors, out DType returnType, out Dictionary<TexlNode, DType> nodeToCoercedTypeMap)
        {
            nodeToCoercedTypeMap = null!;
            returnType = ReturnType;
            var arg0 = argTypes.Length > 0 ? argTypes[0] : DType.Invalid;
            var ok = true;
            for (var i = 0; i < argTypes.Length; i++)
            {
                if (Fits(Expected(i), argTypes[i])) continue;
                // Booléen attendu (Assert) : message de Studio, avec les types
                if (Expected(i) == 'B')
                    errors.EnsureError(DocumentErrorSeverity.Severe, args[i], TexlStrings.ErrBadType_ExpectedType_ProvidedType, DType.Boolean.GetKindString(), argTypes[i].GetKindString());
                else
                    errors.EnsureError(DocumentErrorSeverity.Severe, args[i], TexlStrings.ErrBadType);
                ok = false;
            }
            // Navigate(écran, transition) : la transition est un enum texte, pas un nombre ni un booléen
            if (Name == "Navigate" && argTypes.Length > 1 && argTypes[1].Kind is DKind.Number or DKind.Decimal or DKind.Boolean)
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[1], TexlStrings.ErrBadType);
                ok = false;
            }
            if (!ok) return false;
            if (_ret == Ret.RowOfArg0 && arg0.IsTable) returnType = arg0.ToRecord();
            if (_ret == Ret.SameAsArg0 && arg0.IsTable) returnType = arg0;
            if (_ret == Ret.SameAsArg1 && argTypes.Length > 1) returnType = argTypes[1];
            // Errors(T) : Record (ligne de T), Column, Message, Error (doc Microsoft, fonction Errors)
            if (_ret == Ret.ErrorsOfArg0)
                returnType = DType.CreateTable(new TypedName(arg0.IsTable ? arg0.ToRecord() : DType.EmptyRecord, new DName("Record")),
                    new TypedName(DType.String, new DName("Column")), new TypedName(DType.String, new DName("Message")),
                    new TypedName(Types.ErrorKindType._type, new DName("Error")));
            // DataSourceInfo(T, DataSourceInfo.X, colonne) : type selon l'information demandée
            if (_ret == Ret.InfoOfArg1 && args.Length > 1 && args[1] is DottedNameNode { Right.Name.Value: var info })
                returnType = info switch
                {
                    "DisplayName" => DType.String,
                    "MaxLength" or "MaxValue" or "MinValue" => DType.Number,
                    "AllowedValues" => StaticType(Ret.UntypedTable),
                    _ => DType.Boolean,
                };
            if (_ret == Ret.ChoicesOfArg0)
            {
                // Choices(Table.Colonne) : la colonne est une table à une colonne de valeurs de choix
                var source = arg0.IsTable ? arg0.GetNames(DPath.Root).ToList() : [];
                returnType = source.Count == 1 && source[0].Type.Kind == DKind.OptionSetValue
                    ? DType.CreateTable(new TypedName(source[0].Type, new DName("Value")))
                    : StaticType(Ret.UntypedTable);
            }
            return true;
        }
    }
}

// Ce que Studio ajoute au moteur open source : fonctions canvas (Navigate, Notify, Choices…), enums globaux,
// objets App, Host et signaux. À l'exécution (Runtime.cs), les appels sont confiés à l'ICanvasHost du RuntimeConfig.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.App.ErrorContainers;
using Microsoft.PowerFx.Core.Errors;
using Microsoft.PowerFx.Core.Functions;
using Microsoft.PowerFx.Core.Localization;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Functions;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;

namespace PpFx;

// Exécution des fonctions canvas : fournie par le runtime (service du RuntimeConfig)
interface ICanvasHost
{
    Task<FormulaValue> InvokeAsync(string name, IReadOnlyList<FormulaValue> args, FormulaType returnType);
}

static class CanvasLibrary
{
    enum Ret { Bool, Text, Number, DateTime, Untyped, UntypedTable, UserRecord, RowOfArg0, ChoicesOfArg0, SameAsArg0 }

    // Nom, arité min et max (-1 : illimitée), retour, fonction de comportement, arguments attendus.
    // Arguments, un caractère par position (le dernier vaut pour les suivants) :
    //   C contrôle ou écran, R record, T table, S valeur simple (texte, nombre, booléen, date, enum : pas de record ni de table), B booléen,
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
        ("RemoveIf", 2, -1, Ret.Bool, true, "TL"),
        ("UpdateIf", 2, -1, Ret.Bool, true, "TL"),
        ("Update", 3, 4, Ret.Bool, true, "TRRS"),
        ("Relate", 2, 2, Ret.Bool, true, "TR"),
        ("Unrelate", 2, 2, Ret.Bool, true, "TR"),
        ("RequestHide", 0, 0, Ret.Bool, true, "*"),
        ("Param", 1, 1, Ret.Text, false, "S"),
        ("User", 0, 0, Ret.UserRecord, false, "*"),
        ("Errors", 1, 2, Ret.UntypedTable, false, "TR"),
        ("DataSourceInfo", 2, 3, Ret.Untyped, false, "TSS"),
        ("RecordInfo", 2, 2, Ret.Bool, false, "RS"),
        ("Validate", 1, 3, Ret.Text, false, "T*"),
        ("Choices", 1, 2, Ret.ChoicesOfArg0, false, "*"),
        ("Defaults", 1, 1, Ret.RowOfArg0, false, "T"),
        ("ParseJSON", 1, 2, Ret.Untyped, false, "S*"),
        ("JSON", 1, 2, Ret.Text, false, "*S"),
        ("IsMatch", 2, 3, Ret.Bool, false, "S"),
        ("Match", 2, 3, Ret.Untyped, false, "S"),
        ("MatchAll", 2, 3, Ret.UntypedTable, false, "S"),
        ("UTCNow", 0, 0, Ret.DateTime, false, "*"),
        ("UTCToday", 0, 0, Ret.DateTime, false, "*"),
        ("IsUTCToday", 1, 1, Ret.Bool, false, "S"),
        ("IsType", 2, 2, Ret.Bool, false, "*"),
        ("GroupBy", 3, -1, Ret.UntypedTable, false, "T*"),
        ("Ungroup", 2, 2, Ret.UntypedTable, false, "T*"),
        ("PDF", 1, 2, Ret.Untyped, false, "C*"),
        ("EncodeHTML", 1, 1, Ret.Text, false, "S"),
        ("Hash", 1, 2, Ret.Text, false, "S"),
        // Test Studio (doc Microsoft : Assert, SetProperty, Trace) ; Assert et SetProperty refusés hors des tests (AppChecker)
        ("Assert", 1, 2, Ret.Bool, true, "BS"),
        ("SetProperty", 2, 2, Ret.Bool, true, "*"),
        ("Trace", 1, 4, Ret.Bool, true, "SSR*"),
    ];
    public static readonly HashSet<string> TestOnly = new(StringComparer.Ordinal) { "Assert", "SetProperty" };
    // Espaces de noms de fonctions canvas non modélisés (Calendar.MonthsLong()…) : appels non vérifiés.
    // Connecteurs (Office365Users…) : ignorés seulement s'ils sont des sources de l'app (sources opaques)
    public static readonly HashSet<string> Namespaces = new(StringComparer.Ordinal) { "Calendar", "Clock", "Host", "Location", "Teams" };

    // Enums propres aux canvas absents du catalogue des contrôles (ceux du moteur, comme Color, sont déjà connus)
    public static readonly Dictionary<string, string[]> Enums = new()
    {
        ["ScreenTransition"] = ["Cover", "CoverRight", "Fade", "None", "UnCover", "UnCoverRight"],
        ["NotificationType"] = ["Error", "Information", "Success", "Warning"],
        ["DataSourceInfo"] = ["AllowedValues", "CreatePermission", "DeletePermission", "DisplayName", "EditPermission", "IsRequired", "MaxLength", "MaxValue", "MinValue", "ReadPermission"],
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
        var known = new HashSet<string>(engine.SupportedFunctions.FunctionNames);
        known.UnionWith(new RecalcEngine(config).GetAllFunctionNames());
        foreach (var f in Functions.Where(f => !known.Contains(f.Name)))
            config.AddFunction(new CanvasFunction(f.Name, f.Min, f.Max, f.Ret, f.Behavior, f.Args));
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

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures() { yield break; }

        public Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel) =>
            info.FunctionServices?.GetService(typeof(ICanvasHost)) is ICanvasHost host
                ? host.InvokeAsync(Name, info.Args, info.ReturnType)
                : Task.FromResult<FormulaValue>(FormulaValue.NewError(new ExpressionError { Message = $"{Name} : pas de runtime", Kind = ErrorKind.NotSupported }, info.ReturnType));

        static DType StaticType(Ret ret) => ret switch
        {
            Ret.Bool => DType.Boolean,
            Ret.Text => DType.String,
            Ret.Number => DType.Number,
            Ret.DateTime => DType.DateTime,
            Ret.UntypedTable => DType.CreateTable(new TypedName(DType.UntypedObject, new Microsoft.PowerFx.Core.Utils.DName("Value"))),
            Ret.UserRecord => UserRecord._type,
            _ => DType.UntypedObject,
        };

        char Expected(int i) => _args[Math.Min(i, _args.Length - 1)];

        static bool Loose(DType t) => t.IsError || t.Kind is DKind.UntypedObject or DKind.Deferred or DKind.Unknown or DKind.ObjNull;

        static bool Fits(char expected, DType t) => Loose(t) || expected switch
        {
            'C' or 'R' => t.IsRecord,
            'T' => t.IsTable,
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
            if (_ret == Ret.ChoicesOfArg0)
            {
                // Choices(Table.Colonne) : la colonne est une table à une colonne de valeurs de choix
                var source = arg0.IsTable ? arg0.GetNames(Microsoft.PowerFx.Core.Utils.DPath.Root).ToList() : [];
                returnType = source.Count == 1 && source[0].Type.Kind == DKind.OptionSetValue
                    ? DType.CreateTable(new TypedName(source[0].Type, new Microsoft.PowerFx.Core.Utils.DName("Value")))
                    : StaticType(Ret.UntypedTable);
            }
            return true;
        }
    }
}
// Ce que Studio ajoute au moteur open source : fonctions canvas (Navigate, Notify, Choices…), enums globaux,
// objets Host et signaux. À l'exécution, les appels sont confiés à l'ICanvasHost du RuntimeConfig (Execution/Runtime).
using System.Globalization;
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
    enum Ret { Bool, Text, Untyped, UntypedTable, TextTable, UserRecord, NfcRecord, RowOfArg0, ChoicesOfArg0, SameAsArg0, SameAsLast, ErrorsOfArg0, InfoOfArg1, GroupedArg0, UngroupedArg0 }

    // Nom, arité min et max (-1 : illimitée), retour, fonction de comportement, arguments attendus.
    // Arguments, un caractère par position (le dernier vaut pour les suivants) :
    //   C contrôle ou écran, R record, T table, M table modifiée par la fonction (1er argument),
    //   S valeur simple (texte, nombre, booléen, date, enum : pas de record ni de table), B booléen,
    //   L condition ou valeur évaluée par ligne de la table du 1er argument (comme Filter),
    //   I nom de colonne en identifiant (comme ShowColumns ; passé en texte),
    //   P nom d'une colonne de la table du 1er argument en identifiant (passé en texte), sinon record, * non vérifié
    static readonly (string Name, int Min, int Max, Ret Ret, bool Behavior, string Args)[] Functions =
    [
        ("Back", 0, 2, Ret.Bool, true, "S"),
        ("Navigate", 1, 3, Ret.Bool, true, "CSR"),
        ("Notify", 1, 3, Ret.Bool, true, "S"),
        ("ReadNFC", 0, 0, Ret.NfcRecord, true, "*"),
        ("ShowHostInfo", 1, 1, Ret.Bool, true, "S"),
        ("Confirm", 1, 2, Ret.Bool, true, "SR"),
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
        // Signal (Location, Compass…)
        ("Disable", 1, 1, Ret.Bool, true, "R"),
        ("Enable", 1, 1, Ret.Bool, true, "R"),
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
        // Colonne en identifiant (Studio 3.24042+ : DataSourceInfo(T, DataSourceInfo.MaxLength, Nom))
        ("DataSourceInfo", 2, 3, Ret.InfoOfArg1, false, "TSI"),
        ("RecordInfo", 2, 2, Ret.Bool, false, "RS"),
        // Validate(T, "colonne", valeur) ou Validate(T, ligne, changements) : forme selon que le 2e argument est un texte
        ("Validate", 3, 3, Ret.Text, false, "TV*"),
        ("Choices", 1, 2, Ret.ChoicesOfArg0, false, "*"),
        ("Defaults", 1, 1, Ret.RowOfArg0, false, "T"),
        ("GroupBy", 3, -1, Ret.GroupedArg0, false, "TI"),
        ("Ungroup", 2, 2, Ret.UngroupedArg0, false, "TI"),
        ("HashTags", 1, 1, Ret.TextTable, false, "S"),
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
        ["HostInfo"] = ["OfflineSync"],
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

    // Fonctions du runtime seulement : cibles des réécritures d'Execution/FormulaRewriter, __Set("v", valeur) (Set aux règles
    // de Studio) et __Track("T", "Patch", Patch(T, …)) (erreurs d'écriture notées pour Errors(T) et la notification, valeur
    // renvoyée telle quelle), __Choices(ShowColumns(T, Col), "T", "Col") (Choices d'une colonne de choix SharePoint : valeurs
    // lues par le connecteur) ;
    // Calendar.* et Clock.*, typées par le moteur mais absentes de son interpréteur
    public static void AddRuntimeFunctions(PowerFxConfig config)
    {
        config.AddFunction(new CanvasFunction("__Set", 2, 2, Ret.Bool, true, "S*"));
        config.AddFunction(new CanvasFunction("__Track", 3, 3, Ret.SameAsLast, true, "SS*"));
        config.AddFunction(new CanvasFunction("__Choices", 3, 3, Ret.ChoicesOfArg0, false, "*SS"));
        config.AddFunction(new LocaleFunction("Calendar", "MonthsLong", TextTable, c => Texts(c.DateTimeFormat.MonthNames[..12])));
        config.AddFunction(new LocaleFunction("Calendar", "MonthsShort", TextTable, c => Texts(c.DateTimeFormat.AbbreviatedMonthNames[..12])));
        config.AddFunction(new LocaleFunction("Calendar", "WeekdaysLong", TextTable, c => Texts(c.DateTimeFormat.DayNames)));
        config.AddFunction(new LocaleFunction("Calendar", "WeekdaysShort", TextTable, c => Texts(c.DateTimeFormat.AbbreviatedDayNames)));
        config.AddFunction(new LocaleFunction("Clock", "AmPm", TextTable, c => Texts(AmPm(c))));
        config.AddFunction(new LocaleFunction("Clock", "AmPmShort", TextTable, c => Texts(AmPm(c).Select(d => d[..Math.Min(1, d.Length)]))));
        config.AddFunction(new LocaleFunction("Clock", "IsClock24", DType.Boolean, c => FormulaValue.New(IsClock24(c))));
    }

    // Horloge sur 24 heures : format d'heure court sans heure sur 12 (h) ; alors ni AM ni PM (doc Microsoft : Clock)
    static bool IsClock24(CultureInfo culture) => !culture.DateTimeFormat.ShortTimePattern.Contains('h');

    static IEnumerable<string> AmPm(CultureInfo culture) => IsClock24(culture) ? []
        : [culture.DateTimeFormat.AMDesignator.ToUpper(culture), culture.DateTimeFormat.PMDesignator.ToUpper(culture)];

    // Table à une colonne Value de textes (HashTags, Calendar, Clock)
    static readonly RecordType TextRecord = RecordType.Empty().Add("Value", FormulaType.String);
    static readonly DType TextTable = TextRecord.ToTable()._type;

    public static TableValue Texts(IEnumerable<string> values) =>
        FormulaValue.NewTable(TextRecord, values.Select(v => FormulaValue.NewRecordFromFields(TextRecord, new NamedValue("Value", FormulaValue.New(v)))));

    public static readonly RecordType UserRecord = RecordType.Empty()
        .Add("FullName", FormulaType.String).Add("Email", FormulaType.String)
        .Add("Image", FormulaType.String).Add("EntraObjectId", FormulaType.Guid);

    // ReadNFC() : identifiant de la balise et ses enregistrements NDEF (doc Microsoft). Fonction mobile : dans le navigateur,
    // elle échoue toujours (erreur rendue, ou notifiée et blank selon la gestion des erreurs de l'app)
    public static readonly RecordType NfcRecord = RecordType.Empty()
        .Add("Identifier", FormulaType.String)
        .Add("NDEFRecords", RecordType.Empty().Add("RTD", FormulaType.String).Add("TNF", FormulaType.Number)
            .Add("Text", FormulaType.String).Add("URI", FormulaType.String).ToTable());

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

    // Information sur la langue de l'évaluation (celle de Text et Language), sans argument
    sealed class LocaleFunction(string ns, string name, DType returnType, Func<CultureInfo, FormulaValue> value)
        : BuiltinFunction(DPath.Root.Append(new DName(ns)), name, (_) => name, FunctionCategories.DateTime, returnType, 0, 0, 0), IFunctionInvoker
    {
        public override bool IsSelfContained => true;

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures() { yield return []; }

        public Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel) =>
            Task.FromResult(value(info.Runner.CultureInfo));
    }

    sealed class CanvasFunction : BuiltinFunction, IFunctionInvoker
    {
        readonly Ret _ret;
        readonly bool _behavior;
        readonly string _args;

        public CanvasFunction(string name, int min, int max, Ret ret, bool behavior, string args)
            : base(name, (_) => name, behavior ? FunctionCategories.Behavior : FunctionCategories.Information, StaticType(ret),
                args.Contains('L') ? -2 : 0, min, max < 0 ? int.MaxValue : max, args.IndexOfAny(['L', 'I']) >= 0 ? [DType.EmptyTable] : [])
        {
            _ret = ret;
            _behavior = behavior;
            _args = args;
            // Arguments évalués par ligne et noms de colonnes : dans la portée de la table du 1er argument, déclarée en paramètre
            // (le binder exige les deux des identifiants, comme pour ShowColumns)
            if (args.IndexOfAny(['L', 'I']) >= 0)
                ScopeInfo = new FunctionScopeInfo(this, usesAllFieldsInScope: true, supportsAsyncLambdas: true, acceptsLiteralPredicates: false);
        }

        public override bool IsSelfContained => !_behavior;

        // Table modifiée : le moteur la passe comme à Patch (copie à l'écriture si elle est partagée)
        public override bool MutatesArg(int argNum, TexlNode arg) => argNum == 0 && _args[0] == 'M';

        // __Track reçoit l'erreur de l'écriture au lieu de la propager sans être appelée
        public override bool IsStrict => Name != "__Track";

        // Noms de colonnes : identifiants que le binder ne résout pas comme des noms (I)
        public override bool HasColumnIdentifiers => _args.Contains('I');

        public override ParamIdentifierStatus GetIdentifierParamStatus(TexlNode node, Features features, int index) => Expected(index) switch
        {
            'I' => ParamIdentifierStatus.AlwaysIdentifier,
            _ => ParamIdentifierStatus.NeverIdentifier,
        };

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures() { yield break; }

        // Arguments évalués par ligne (L) : liés à la portée de l'appel, comme les lambdas des fonctions du moteur ; le runtime
        // leur donne la ligne (Execution/Runtime.Tables : InRow)
        public Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel) =>
            info.FunctionServices?.GetService(typeof(ICanvasHost)) is ICanvasHost host
                ? host.InvokeAsync(Name, [.. info.Args.Select(a => a is LambdaFormulaValue l ? new LambdaFormulaValue(l.IRContext, l._tree, l._runner, info.Context) : a)], info.ReturnType)
                : Task.FromResult<FormulaValue>(FormulaValue.NewError(new ExpressionError { Message = T($"{Name} : pas de runtime"), Kind = ErrorKind.NotSupported }, info.ReturnType));

        static DType StaticType(Ret ret) => ret switch
        {
            Ret.Bool => DType.Boolean,
            Ret.Text => DType.String,
            Ret.UntypedTable or Ret.GroupedArg0 or Ret.UngroupedArg0 => DType.CreateTable(new TypedName(DType.UntypedObject, new DName("Value"))),
            Ret.TextTable => TextTable,
            Ret.UserRecord => UserRecord._type,
            Ret.NfcRecord => NfcRecord._type,
            _ => DType.UntypedObject,
        };

        char Expected(int i) => _args[Math.Min(i, _args.Length - 1)];

        static bool Loose(DType t) => t.IsError || t.Kind is DKind.UntypedObject or DKind.Deferred or DKind.Unknown or DKind.ObjNull;

        static bool Fits(char expected, DType t) => Loose(t) || expected switch
        {
            'C' or 'R' => t.IsRecord,
            // Validate : ligne, ou nom de la colonne en texte
            'V' => t.IsRecord || t.Kind == DKind.String,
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
            if (Name == "Validate" && argTypes.Length > 2 && !Validated(args, argTypes, errors)) ok = false;
            if (!ok) return false;
            if (_ret == Ret.RowOfArg0 && arg0.IsTable) returnType = arg0.ToRecord();
            if (_ret == Ret.SameAsArg0 && arg0.IsTable) returnType = arg0;
            if (_ret == Ret.SameAsLast) returnType = argTypes[^1];
            if (_ret == Ret.GroupedArg0 && arg0.IsTable && !Grouped(context, args, arg0, errors, out returnType)) return false;
            if (_ret == Ret.UngroupedArg0 && arg0.IsTable && !Ungrouped(context, args, arg0, errors, out returnType)) return false;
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
                // Colonne de choix SharePoint : record {Value} (choix simple) ou table de ces records (multiple) → table de records {Value}
                returnType = source.Count != 1 ? StaticType(Ret.UntypedTable)
                    : source[0].Type.Kind == DKind.OptionSetValue ? DType.CreateTable(new TypedName(source[0].Type, new DName("Value")))
                    : source[0].Type.Kind is DKind.Record or DKind.Table && source[0].Type.TryGetType(new DName("Value"), out _)
                        ? source[0].Type.ToRecord().ToTable()
                    : StaticType(Ret.UntypedTable);
            }
            return true;
        }

        // GroupBy(T, c1…, g) : colonnes c1… de T, et g, table des autres colonnes (doc Microsoft : GroupBy). Types tirés de
        // celui de T, qui garde ses noms d'affichage
        bool Grouped(CheckTypesContext context, TexlNode[] args, DType table, IErrorContainer errors, out DType returnType)
        {
            returnType = ReturnType;
            var grouped = new List<DName>();
            for (var i = 1; i < args.Length - 1; i++)
            {
                if (!TryGetColumnLogicalName(table, context.Features.SupportColumnNamesAsIdentifiers, args[i], errors, out var column)) return false;
                grouped.Add(column);
            }
            if (args[^1] is not FirstNameNode { Ident.Name: var group })
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[^1], TexlStrings.ErrExpectedIdentifierArg_Name, args[^1]);
                return false;
            }
            if (grouped.Contains(group))
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[^1], TexlStrings.ErrColExists_Name, group);
                return false;
            }
            var (outer, inner, fError) = (table, table, false);
            foreach (var column in table.GetNames(DPath.Root).Select(c => c.Name))
                if (grouped.Contains(column)) inner = inner.Drop(ref fError, DPath.Root, column);
                else outer = outer.Drop(ref fError, DPath.Root, column);
            returnType = outer.Add(ref fError, DPath.Root, group, inner);
            return !fError;
        }

        // Validate : colonne en texte par son nom logique ; changements en record, aux noms logiques des colonnes de T (noms
        // d'affichage refusés, vérifié dans Power Apps)
        static bool Validated(TexlNode[] args, DType[] argTypes, IErrorContainer errors)
        {
            var table = argTypes[0];
            if (argTypes[1].Kind == DKind.String)
            {
                if (args[1] is not StrLitNode { Value: var column } || !table.IsTable || table.TryGetType(new DName(column), out _)) return true;
                errors.EnsureError(DocumentErrorSeverity.Severe, args[1], TexlStrings.ErrColDNE_Name, column);
                return false;
            }
            if (!Fits('R', argTypes[2]))
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[2], TexlStrings.ErrBadType);
                return false;
            }
            if (!table.IsTable || !argTypes[2].IsRecord) return true;
            foreach (var field in argTypes[2].GetNames(DPath.Root))
                if (!table.TryGetType(field.Name, out _))
                {
                    errors.EnsureError(DocumentErrorSeverity.Severe, args[2], TexlStrings.ErrColDNE_Name, field.Name.Value);
                    return false;
                }
            return true;
        }

        // Ungroup(T, g) : colonnes de T hors g, et celles de g ; colonne des deux : celle de T (vérifié dans Power Apps)
        bool Ungrouped(CheckTypesContext context, TexlNode[] args, DType table, IErrorContainer errors, out DType returnType)
        {
            returnType = ReturnType;
            if (!TryGetColumnLogicalName(table, context.Features.SupportColumnNamesAsIdentifiers, args[1], errors, out var group, out var groupType)) return false;
            if (!groupType.IsTable)
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[1], TexlStrings.ErrBadType_ExpectedType_ProvidedType, DType.EmptyTable.GetKindString(), groupType.GetKindString());
                return false;
            }
            var fError = false;
            var result = table.Drop(ref fError, DPath.Root, group);
            foreach (var column in groupType.GetNames(DPath.Root))
                if (!result.Contains(column.Name)) result = result.Add(ref fError, DPath.Root, column.Name, column.Type);
            returnType = result;
            return !fError;
        }
    }
}

// Moteur Power Fx aux règles de Studio : Self et Parent résolus (le binder les exige d'un « contrôle courant »),
// Filter à plusieurs conditions (refusé par les règles Power Fx V1 du moteur open source, accepté par Studio), Distinct.
// Sert au typage (AppTypes) ; l'exécution passe par le moteur standard, sur les formules réécrites par Execution/FormulaRewriter.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.App.Controls;
using Microsoft.PowerFx.Core.App.ErrorContainers;
using Microsoft.PowerFx.Core.Binding;
using Microsoft.PowerFx.Core.Binding.BindInfo;
using Microsoft.PowerFx.Core.Entities;
using Microsoft.PowerFx.Core.Errors;
using Microsoft.PowerFx.Core.Functions;
using Microsoft.PowerFx.Core.Localization;
using Microsoft.PowerFx.Core.Texl.Builtins;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Core.Utils;
using Microsoft.PowerFx.Functions;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;

namespace PpCanvas.Typing;

sealed class StudioEngine : Engine
{
    // Portée de la formule en cours de typage (une formule à la fois)
    public ReadOnlySymbolTable? Current;
    public RecordType? SelfType;
    public RecordType? ParentType;

    public StudioEngine(PowerFxConfig config) : base(config)
    {
        var functions = new SymbolTable { DebugName = "builtins" };
        // Distinct : fourni par RecalcEngine (exécution), absent d'Engine
        functions.AddFunctions(new TexlFunctionSet(SupportedFunctions.Functions.Functions.Where(f => f.Name != "Filter")
            .Append(new CanvasFilter()).Append(Library.DistinctInterpreterFunction)));
        SupportedFunctions = functions;
    }

#pragma warning disable CS0672
    public override INameResolver CreateResolver() =>
        new CanvasSymbols(this, Current == null ? [GetCombinedEngineSymbols()] : [Current, GetCombinedEngineSymbols()]);
#pragma warning restore CS0672

    sealed class CanvasSymbols(StudioEngine engine, ReadOnlySymbolTable[] tables) : ComposedReadOnlySymbolTable(tables), INameResolver
    {
        IExternalEntity INameResolver.CurrentEntity => engine.SelfType == null ? null! : new CurrentControl(engine.SelfType._type);
        bool INameResolver.LookupSelf(out NameLookupInfo info) => Lookup(engine.SelfType, out info);
        bool INameResolver.LookupParent(out NameLookupInfo info) => Lookup(engine.ParentType, out info);

        static bool Lookup(RecordType? type, out NameLookupInfo info)
        {
            info = type == null ? default : new NameLookupInfo(BindKind.PowerFxResolvedObject, type._type, DPath.Root, 0);
            return type != null;
        }
    }

    sealed class CurrentControl(DType type) : IExternalControl
    {
        public DName EntityName => new("Self");
        public DType Type => type;
        public IExternalControlTemplate Template => null!;
        public bool IsComponentControl => false;
        public IExternalControl TopParentOrSelf => this;
        public string DisplayName => "Self";
        public bool IsReplicable => false;
        public bool IsAppInfoControl => false;
        public DType ThisItemType => DType.Invalid;
        public bool IsAppGlobalControl => false;
        public bool IsCommandComponentInstance => false;
        public bool IsDescendentOf(IExternalControl controlInfo) => false;
        public IExternalRule GetRule(string propertyInvariantName) => null!;
        public bool TryGetRule(string dName, out IExternalRule rule)
        {
            rule = null!;
            return false;
        }
    }

    // FilterFunction du moteur, sans la limite à deux arguments
    sealed class CanvasFilter : FilterFunctionBase
    {
        public CanvasFilter()
            : base("Filter", TexlStrings.AboutFilter, FunctionCategories.Table, DType.EmptyTable, -2, 2, int.MaxValue, DType.EmptyTable)
        {
            ScopeInfo = new FunctionScopeInfo(this, usesAllFieldsInScope: true, supportsAsyncLambdas: true, acceptsLiteralPredicates: false);
        }

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures()
        {
            yield return [TexlStrings.FilterArg1, TexlStrings.FilterArg2];
        }

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures(int arity) =>
            arity > 2 ? GetGenericSignatures(arity, TexlStrings.FilterArg1, TexlStrings.FilterArg2) : base.GetSignatures(arity);

        public override bool CheckTypes(CheckTypesContext context, TexlNode[] args, DType[] argTypes, IErrorContainer errors, out DType returnType, out Dictionary<TexlNode, DType> nodeToCoercedTypeMap)
        {
            var ok = base.CheckTypes(context, args, argTypes, errors, out returnType, out nodeToCoercedTypeMap);
            ok &= ScopeInfo.CheckInput(context.Features, args[0], argTypes[0], errors, out var typeScope);
            returnType = typeScope.ToTable();
            return ok;
        }

        public override void CheckSemantics(TexlBinding binding, TexlNode[] args, DType[] argTypes, IErrorContainer errors)
        {
            base.CheckSemantics(binding, args, argTypes, errors);
            for (var i = 1; i < args.Length; i++)
            {
                if (!DType.Boolean.Accepts(argTypes[i], exact: true, useLegacyDateTimeAccepts: false, binding.Features.PowerFxV1CompatibilityRules)
                    && !argTypes[i].CoercesTo(DType.Boolean, aggregateCoercion: true, isTopLevelCoercion: false, binding.Features))
                    errors.EnsureError(DocumentErrorSeverity.Severe, args[i], TexlStrings.ErrBooleanExpected);
            }
        }
    }
}

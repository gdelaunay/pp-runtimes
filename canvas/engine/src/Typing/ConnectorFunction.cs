// Opérations des connecteurs (Model/Connector) en fonctions Power Fx, dans l'espace de noms du connecteur
// ('Utilisateursd’Office365'.MyProfileV2()), comme Studio : paramètres obligatoires en arguments, dans l'ordre de la WADL,
// optionnels dans un dernier argument record ({top: 5}) ; résultat d'après le type de la réponse, true sans réponse.
// Écriture (méthode autre que GET) : réservée aux formules d'action. Exécution : IConnectorHost (Execution/Runtime.Connectors).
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
using PpCanvas.Model;

namespace PpCanvas.Typing;

// Appels des connecteurs : fournis par le runtime (service du RuntimeConfig). Args : obligatoires puis, s'il est passé, le
// record des optionnels
interface IConnectorHost
{
    Task<FormulaValue> InvokeAsync(Connector connector, Operation operation, IReadOnlyList<FormulaValue> args, FormulaType returnType);
}

sealed class ConnectorFunction : BuiltinFunction, IFunctionInvoker
{
    // Types imbriqués suivis (réponses récursives : responsable d'un utilisateur…) ; au-delà, objet non typé
    const int MaxDepth = 6;

    readonly Connector _connector;
    readonly Operation _operation;
    readonly int _required;
    readonly Dictionary<string, DType> _optional;

    ConnectorFunction(Connector connector, Operation operation, DType returns, DType[] required, Dictionary<string, DType> optional)
        : base(new DPath().Append(new DName(connector.Name)), operation.Name, operation.Name, _ => operation.Name,
            operation.Behavior ? FunctionCategories.Behavior : FunctionCategories.Information, returns, 0, required.Length,
            required.Length + (optional.Count > 0 ? 1 : 0), required)
    {
        _connector = connector;
        _operation = operation;
        _required = required.Length;
        _optional = optional;
    }

    public static ConnectorFunction Create(Connector connector, Operation operation)
    {
        var required = operation.Params.Where(p => p.Required).Select(p => Type(connector, p.Type)._type).ToArray();
        var optional = operation.Params.Where(p => !p.Required).ToDictionary(p => p.Name, p => Type(connector, p.Type)._type, StringComparer.Ordinal);
        var returns = operation.Response is { } response ? Type(connector, response) : FormulaType.Boolean;
        return new ConnectorFunction(connector, operation, returns._type, required, optional);
    }

    // Type Power Fx d'un type de la WADL : tableau de scalaires en table à une colonne Value, comme Studio
    public static FormulaType Type(Connector connector, WadlType type, int depth = 0) => type switch
    {
        _ when depth > MaxDepth => FormulaType.UntypedObject,
        WadlRef r => connector.Types.TryGetValue(r.Name, out var named) ? Type(connector, named, depth) : FormulaType.UntypedObject,
        WadlScalar { Kind: "string" or "image" } => FormulaType.String,
        // Corps binaire : une image ou un média (AddMedia1.Media, Camera1.Photo, fichier de l'app)
        WadlScalar { Kind: "blob" } => Types.Image,
        WadlScalar { Kind: "number" or "integer" } => FormulaType.Number,
        WadlScalar { Kind: "boolean" } => FormulaType.Boolean,
        WadlScalar { Kind: "dateTimeString" } => FormulaType.DateTime,
        WadlScalar { Kind: "dateString" } => FormulaType.Date,
        WadlArray a => Type(connector, a.Items, depth + 1) is RecordType row ? row.ToTable() : TableType.Empty().Add("Value", Type(connector, a.Items, depth + 1)),
        WadlObject o => o.Properties.Where(p => DName.IsValidDName(p.Name)).DistinctBy(p => p.Name)
            .Aggregate(RecordType.Empty(), (record, p) => record.Add(p.Name, Type(connector, p.Type, depth + 1))),
        _ => FormulaType.UntypedObject,
    };

    public override bool IsSelfContained => !_operation.Behavior;

    public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures()
    {
        yield return Enumerable.Repeat<TexlStrings.StringGetter>(_ => Name, MaxArity).ToArray();
    }

    // Obligatoires : vérifiés et convertis comme pour une fonction standard ; record des optionnels : champs connus, de type accepté
    public override bool CheckTypes(CheckTypesContext context, TexlNode[] args, DType[] argTypes, IErrorContainer errors, out DType returnType, out Dictionary<TexlNode, DType> nodeToCoercedTypeMap)
    {
        var ok = base.CheckTypes(context, args[.._required], argTypes[.._required], errors, out returnType, out nodeToCoercedTypeMap);
        if (args.Length == _required) return ok;
        var options = argTypes[_required];
        if (!options.IsRecord)
        {
            errors.EnsureError(DocumentErrorSeverity.Severe, args[_required], TexlStrings.ErrNeedRecord);
            return false;
        }
        foreach (var field in options.GetNames(DPath.Root))
        {
            if (!_optional.TryGetValue(field.Name.Value, out var expected))
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[_required], TexlStrings.ErrBadSchema_AdditionalField, args[_required].ToString(), field.Name.Value);
                ok = false;
            }
            else if (!expected.Accepts(field.Type, exact: true, useLegacyDateTimeAccepts: false, usePowerFxV1CompatibilityRules: true))
            {
                errors.EnsureError(DocumentErrorSeverity.Severe, args[_required], TexlStrings.ErrColumnTypeMismatch_ColName_ExpectedType_ActualType, field.Name.Value, expected.GetKindString(), field.Type.GetKindString());
                ok = false;
            }
        }
        return ok;
    }

    public Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel) =>
        info.FunctionServices?.GetService(typeof(IConnectorHost)) is IConnectorHost host
            ? host.InvokeAsync(_connector, _operation, info.Args, info.ReturnType)
            : Task.FromResult<FormulaValue>(FormulaValue.NewError(new ExpressionError { Message = T($"{_connector.Name}.{Name} : pas de runtime"), Kind = ErrorKind.NotSupported }, info.ReturnType));
}

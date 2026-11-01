// Valeur d'un contrôle, d'un écran ou de l'App dans les formules : propriétés évaluées par le runtime à chaque lecture
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed class ControlRecord(Runtime runtime, Element element, RecordType type) : RecordValue(type)
{
    public Element Element => element;

    public override bool TryGetField(FormulaType fieldType, string fieldName, out FormulaValue result)
    {
        result = runtime.PropertyAsync(element, fieldName, fieldType).GetAwaiter().GetResult();
        return true;
    }

    public override async Task<(bool Result, FormulaValue Value)> TryGetFieldAsync(FormulaType fieldType, string fieldName, CancellationToken cancellationToken) =>
        (true, await runtime.PropertyAsync(element, fieldName, fieldType));

    public override object ToObject() => element.Name;
}

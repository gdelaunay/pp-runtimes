// Valeur d'un contrôle, d'un écran ou de l'App dans les formules : propriétés évaluées par le runtime à chaque lecture ;
// contrôle de modèle lu dans une ligne donnée de sa galerie (Row : Galerie.Selected.contrôle)
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed class ControlRecord(Runtime runtime, Element element, RecordType type, (string Gallery, int Index)? row = null) : RecordValue(type)
{
    public Element Element => element;

    Task<FormulaValue> Read(string fieldName, FormulaType fieldType) => row is { } r
        ? runtime.PropertyInRowAsync(element, fieldName, fieldType, r.Gallery, r.Index)
        : runtime.PropertyAsync(element, fieldName, fieldType);

    public override bool TryGetField(FormulaType fieldType, string fieldName, out FormulaValue result)
    {
        result = Read(fieldName, fieldType).GetAwaiter().GetResult();
        return true;
    }

    public override async Task<(bool Result, FormulaValue Value)> TryGetFieldAsync(FormulaType fieldType, string fieldName, CancellationToken cancellationToken) =>
        (true, await Read(fieldName, fieldType));

    public override object ToObject() => element.Name;
}

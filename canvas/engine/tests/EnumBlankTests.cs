// Texte vide là où une énumération fermée est attendue : aucune option ne porte ce libellé, la valeur est vide, pas une
// erreur. Le défaut « "" » des BorderStyle/FontWeight au catalogue (relevé dans Studio) doit se publier sans erreur —
// comme le défaut StartOfWeek, mais ici le libellé vide ne correspond à aucune option (Enum:Font, lui, est du texte).
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class EnumBlankTests
{
    [Fact]
    public async Task EmptyStringDefaultOnClosedEnumPublishesBlank()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        FormulaValue? value = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Props.TryGetValue("prsAna.BorderStyle", out var v)) value = v;
        };
        await runtime.StartAsync();
        Assert.IsType<BlankValue>(value);
    }
}
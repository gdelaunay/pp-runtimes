// Littéral texte constant là où une énumération fermée est attendue : le libellé vide donne vide, un libellé qui nomme une
// option donne cette option — pas une erreur. Défauts texte du catalogue relevés dans Studio : « "" » des
// BorderStyle/FontWeight (Enum:Font, lui, est du texte), « "no" »/« "yes" »/« "Reflow" » de PowerAppsOneGrid.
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
        await runtime.StartOnAsync("Modernes");
        Assert.IsType<BlankValue>(value);
    }

    [Fact]
    public async Task TextLiteralDefaultNamingAnOptionPublishesThatOption()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        FormulaValue? selection = null, reflow = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Props.TryGetValue("oneGrid.EnableMultipleSelection", out var s)) selection = s;
            if (batch.Props.TryGetValue("oneGrid.ReflowBehavior", out var r)) reflow = r;
        };
        await runtime.StartOnAsync("Modernes");
        Assert.Equal("no", Assert.IsType<OptionSetValue>(selection).Option);
        Assert.Equal("Reflow", Assert.IsType<OptionSetValue>(reflow).Option);
    }
}
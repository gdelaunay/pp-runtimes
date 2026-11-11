// StartOfWeek d'un ModernDatePicker : enum déjà connue du moteur Power Fx (comme Color), absente de la table d'enums de
// l'app. Son type doit venir du moteur, sinon la propriété retombe sur Opaque et le moteur refuse d'y contraindre la valeur
// d'enum (« le type Enum (StartOfWeek) ne peut pas être contraint au type source Dynamic ») — erreur publiée (ROADMAP).
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class StartOfWeekTests
{
    [Fact]
    public async Task DefaultPublishedWithoutError()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        FormulaValue? value = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Props.TryGetValue("dpModerne.StartOfWeek", out var v)) value = v;
        };
        await runtime.StartAsync();
        var option = Assert.IsType<OptionSetValue>(value);
        Assert.Equal("Sunday", option.Option);
    }
}

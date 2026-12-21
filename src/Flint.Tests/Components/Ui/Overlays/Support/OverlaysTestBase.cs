using Flint.Components.Ui;
using Flint.Components.Ui.Foundations;
using Flint.Components.Ui.Overlays;
using Flint.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Components.Ui.Overlays.Support;

public abstract class OverlaysTestBase : ComponentTestBase
{
    // The module as the components import it; in Loose mode it records every call and answers with defaults
    protected OverlaysTestBase() => Overlay = JSInterop.SetupModule(OverlayModule.ModulePath);

    protected OverlaysTestData Overlays => Data.Overlays;

    protected BunitJSInterop Overlay { get; }

    // The clock the toasts run on, standing at the test's own instant until a test advances it
    protected FakeTimeProvider Time => field ??= new FakeTimeProvider(Overlays.Now);

    // Resolved after the first render, which registers it
    protected ToastService Toasts => Services.GetRequiredService<ToastService>();

    protected override void InitializeComponentServices()
    {
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddUi();
    }

    // The trigger a popover or a menu hands its attributes to, as a page writes it with @attributes="context"
    protected Action<ComponentParameterCollectionBuilder<Button>> TriggerButton(
        IReadOnlyDictionary<string, object> attributes) =>
        button => button
            .Add(trigger => trigger.AdditionalAttributes, attributes)
            .AddChildContent(Overlays.TriggerLabel);

    // A toast's action that notes its text in the steps when it runs, for the order of what a click does
    protected static ToastAction RecordedAction(string text, List<string> steps) =>
        new(text, () =>
        {
            steps.Add(text);
            return Task.CompletedTask;
        });
}

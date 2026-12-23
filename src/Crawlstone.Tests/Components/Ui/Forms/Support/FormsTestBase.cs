using Crawlstone.Components.Ui.Forms;
using Crawlstone.Components.Ui.Primitives;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Ui.Forms.Support;

public abstract class FormsTestBase : ComponentTestBase
{
    // Before any render, as a test may resolve a service of its own first
    protected FormsTestBase() => Services.AddSingleton<TimeProvider>(Time);

    protected FormsTestData Forms => Data.Forms;

    // The clock the select's typed letters run on, standing still until a test advances it
    protected FakeTimeProvider Time { get; } = new();

    // The context a FormField cascades: its ids, with every state off
    protected FieldContext Field() =>
        new(
            ControlId: Forms.ControlId,
            LabelId: Forms.LabelId,
            DescribedBy: Forms.DescriptionId,
            Invalid: false,
            Disabled: false,
            Required: false
        );

    // A field that marks every state, for the tests of what a control takes from it
    protected FieldContext MarkedField() =>
        Field() with
        {
            Invalid = true,
            Disabled = true,
            Required = true
        };

    // One item per postage, each labelled with its name
    protected IRenderedComponent<RadioGroup<Postage>> RenderPostage(
        Action<ComponentParameterCollectionBuilder<RadioGroup<Postage>>> parameters)
    {
        return Render<RadioGroup<Postage>>(group =>
        {
            parameters(group);

            foreach (var postage in Enum.GetValues<Postage>())
            {
                group.AddChildContent<RadioGroupItem<Postage>>(item => item
                    .Add(radio => radio.Value, postage)
                    .AddChildContent(postage.ToString()));
            }
        });
    }
}

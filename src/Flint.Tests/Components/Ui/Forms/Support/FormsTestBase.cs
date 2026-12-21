using Flint.Components.Ui.Forms;
using Flint.Components.Ui.Primitives;

namespace Flint.Tests.Components.Ui.Forms.Support;

public abstract class FormsTestBase : ComponentTestBase
{
    protected FormsTestData Forms => Data.Forms;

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
}

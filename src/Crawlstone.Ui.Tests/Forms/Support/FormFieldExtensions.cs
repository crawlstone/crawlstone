using Crawlstone.Ui.Forms.Fields;
using Crawlstone.Ui.Forms.Selects;

namespace Crawlstone.Ui.Tests.Forms.Support;

public static class FormFieldExtensions
{
    extension(IRenderedComponent<FormField> cut)
    {
        // Several messages are list items, a single one is the error's own text
        public IReadOnlyList<string> ErrorItems() =>
        [
            .. cut
                .FindAll(".form-field-error li")
                .Select(item => item.TextContent)
        ];
    }
}

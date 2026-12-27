using Crawlstone.Components.Accounts;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Accounts.Support;

public static class AccountPageExtensions
{
    extension(IRenderedComponent<AccountPage> cut)
    {
        public Task ClickAsync(string text) =>
            cut.InvokeAsync(() => cut
                .FindAll("button")
                .First(button => button.TextContent.Trim() == text)
                .ClickAsync(new()));

        public async Task TypeAsync(string form, int field, string value)
        {
            var input = cut.FindAll($"{form} input")[field];
            await input.InputAsync(new ChangeEventArgs { Value = value });
        }

        public Task SubmitAsync(string form) => cut.InvokeAsync(() => cut.Find(form).SubmitAsync());

        public IEnumerable<string> Errors() =>
            cut.FindAll(".form-field-error").Select(error => error.TextContent.Trim());
    }
}

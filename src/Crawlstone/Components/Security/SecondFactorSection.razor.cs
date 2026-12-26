using Crawlstone.Security.Accounts;
using Crawlstone.Security.Forms;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Security;

public partial class SecondFactorSection
{
    // Null for a refusal, which made none
    private async Task<string?> MakeCodesAsync()
    {
        if (_key?.StepOf(_entered.Code!.Replace(" ", ""), Time.GetUtcNow()) is null)
        {
            Refuse(nameof(SecondFactorForm.Code), CodeOutcome.Wrong.Problem!);
            return null;
        }

        // The fake admin of Development has no account before this
        var account = await Accounts.FindOrCreateAsync(User.AccountId, UserName, CancellationToken.None);
        if (!DashboardAccounts.IsPasswordOrNone(account, _entered.Password ?? ""))
        {
            Refuse(nameof(SecondFactorForm.Password), "This isn't your password.");
            return null;
        }

        var codes = await Accounts.TurnOnAsync(account.Id, _key, CancellationToken.None);
        if (codes is not null) return string.Join(' ', codes);

        _failure = "It was turned on elsewhere meanwhile. Reload the page.";
        return null;
    }

    // False when it failed, which the dialog then says
    private async Task<bool> TryAsync(Func<Task> change)
    {
        try
        {
            await change();
            return true;
        }
        catch (Exception exception) when (exception is not NavigationException)
        {
            _failure = "Couldn't save this. Try again.";
            return false;
        }
    }

    private void Refuse(string field, string problem)
    {
        var problems = new Dictionary<string, string[]>
        {
            [field] = [problem]
        };

        _form?.Show(problems);
    }

    private void SignInAgain() => Navigation.Refresh(forceReload: true);
}

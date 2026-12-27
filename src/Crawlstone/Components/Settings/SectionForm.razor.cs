using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Components.Settings;

public partial class SectionForm
{
    private const string Overtaken = "Someone changed these settings meanwhile. Look at them and try again.";

    private async Task SaveAsync(Dictionary<string, string?> values, int revision)
    {
        if (_pending) return;

        _pending = true;
        _saved = false;
        _failure = null;
        _errors = [];

        try
        {
            var result = await Editor.SaveAsync(State.Section, values, revision, By, CancellationToken.None);
            Take(result);
            await TellDraftsAsync();
            await Changed.InvokeAsync();
        }
        catch (Exception exception)
        {
            // The exception's type alone: a message could quote a value, which may be a secret
            Logger.LogWarning(
                "Saving {Section} failed with {Exception}", State.Section.Key, exception.GetType().Name);
            _failure = "Couldn't save. Try again.";
        }
        finally
        {
            _pending = false;
            _focus.Ask(FocusSaveAsync);
        }
    }

    private void Take(SaveResult result)
    {
        switch (result.Outcome)
        {
            case SettingOutcome.Refused:
                _errors = result.Failures
                    .GroupBy(failure => failure.Name)
                    .ToDictionary(group => group.Key, group => string.Join(' ', group.Select(item => item.Message)));
                break;
            case SettingOutcome.Conflict:
                // With drafts the form says so itself once it has the newer state
                if (_drafts.Count == 0) _failure = Overtaken;
                break;
            default:
                _drafts.Clear();
                _saved = true;
                break;
        }
    }

    private Task TellDraftsAsync()
    {
        var hasDrafts = _drafts.Count > 0;
        if (hasDrafts == _hadDrafts) return Task.CompletedTask;

        _hadDrafts = hasDrafts;
        return HasDraftsChanged.InvokeAsync(hasDrafts);
    }

    // Whoever has left the form keeps the focus
    private ValueTask FocusSaveAsync() => FocusOf.FocusFromAsync(_root, _save?.Element);
}

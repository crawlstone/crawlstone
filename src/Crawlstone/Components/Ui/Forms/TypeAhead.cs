namespace Crawlstone.Components.Ui.Forms;

// The letters typed quickly after one another, which find an option the way a native select does (APG select-only)
internal sealed class TypeAhead(TimeProvider time)
{
    // Long enough for a word typed at an ordinary pace, short enough that the next letter starts over
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(500);

    private string _typed = "";

    private long _typedAt;

    public bool IsTyping => _typed.Length > 0 && time.GetElapsedTime(_typedAt) < Pause;

    // The option the letters name, searched from the active one and around the end; -1 when none starts with them
    public int Find(string key, IReadOnlyList<string> texts, int active)
    {
        _typed = IsTyping
            ? _typed + key
            : key;
        _typedAt = time.GetTimestamp();

        // One letter typed again and again steps through the options that start with it
        var repeated = _typed.All(letter => letter == _typed[0]);
        var query = repeated
            ? key
            : _typed;
        var start = repeated
            ? active + 1
            : Math.Max(active, 0);

        for (var offset = 0; offset < texts.Count; offset++)
        {
            var index = (start + offset) % texts.Count;
            if (texts[index].StartsWith(query, StringComparison.CurrentCultureIgnoreCase)) return index;
        }

        return -1;
    }

    public void Clear() => _typed = "";
}

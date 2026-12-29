namespace Crawlstone.Engine.Fetch.Http;

// Goes with a request and tells whether a connection was opened for it, or it took one that was open
internal sealed class DialMark
{
    private static readonly HttpRequestOptionsKey<DialMark> Key = new("Crawlstone.DialMark");

    private volatile bool _hasDialed;

    public bool HasDialed => _hasDialed;

    public static DialMark On(HttpRequestMessage message)
    {
        var mark = new DialMark();
        message.Options.Set(Key, mark);

        return mark;
    }

    public static void Dialed(HttpRequestMessage message)
    {
        if (message.Options.TryGetValue(Key, out var mark)) mark._hasDialed = true;
    }
}

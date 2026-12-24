namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>How one vendor's refusal looks (docs/plan/research/engine.md §8).</summary>
internal sealed record BlockSignature(string Vendor)
{
    private const string SetCookie = "Set-Cookie";

    // A header that says "challenge" itself, whatever the status; the value is a part of the header's
    public (string Name, string Value)[] ChallengeHeaders { get; init; } = [];

    // Headers and cookies that good pages carry too: they only name who refused
    public (string Name, string Value)[] HintHeaders { get; init; } = [];

    public string[] HintCookies { get; init; } = [];

    // Parts of a challenge page; an entry with several needs them all
    public string[][] Fragments { get; init; } = [];

    // Those that stand on nothing but a challenge page, which then may come with status 200
    public string[][] OkFragments { get; init; } = [];

    // A page that says more than this is no such one
    public int MostOkText { get; init; } = 500;

    public bool HasChallengeHeader(IReadOnlyDictionary<string, string> headers) =>
        ChallengeHeaders.Any(header => HasHeader(headers, header));

    /// <summary>Whether a page of that status and so many visible characters is a challenge page.</summary>
    public bool IsChallenge(int status, int characters, string text) =>
        status switch
        {
            200 => characters <= MostOkText && HasOneOf(OkFragments, text),
            202 or 401 or 403 or 405 or 429 or 503 => HasOneOf(Fragments, text) || HasOneOf(OkFragments, text),
            _ => false
        };

    public bool IsHinted(IReadOnlyDictionary<string, string> headers) =>
        HintHeaders.Any(header => HasHeader(headers, header)) || HintCookies.Any(cookie => SetsCookie(headers, cookie));

    private static bool HasOneOf(string[][] fragments, string text) =>
        fragments.Any(parts => parts.All(part => text.Contains(part, StringComparison.OrdinalIgnoreCase)));

    private static bool HasHeader(IReadOnlyDictionary<string, string> headers, (string Name, string Value) header) =>
        headers.TryGetValue(header.Name, out var value)
        && value.Contains(header.Value, StringComparison.OrdinalIgnoreCase);

    private static bool SetsCookie(IReadOnlyDictionary<string, string> headers, string cookie) =>
        headers.TryGetValue(SetCookie, out var cookies)
        && $", {cookies}".Contains($", {cookie}", StringComparison.OrdinalIgnoreCase);
}

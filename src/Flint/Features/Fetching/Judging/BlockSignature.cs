namespace Flint.Features.Fetching.Judging;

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

    // Whether the vendor sends its challenge page with status 200
    public bool AnswersOk { get; init; }

    public bool HasChallengeHeader(IReadOnlyDictionary<string, string> headers) =>
        ChallengeHeaders.Any(header => HasHeader(headers, header));

    public bool HasFragment(string text) =>
        Fragments.Any(parts => parts.All(part => text.Contains(part, StringComparison.OrdinalIgnoreCase)));

    public bool IsHinted(IReadOnlyDictionary<string, string> headers) =>
        HintHeaders.Any(header => HasHeader(headers, header)) || HintCookies.Any(cookie => SetsCookie(headers, cookie));

    private static bool HasHeader(IReadOnlyDictionary<string, string> headers, (string Name, string Value) header) =>
        headers.TryGetValue(header.Name, out var value)
        && value.Contains(header.Value, StringComparison.OrdinalIgnoreCase);

    private static bool SetsCookie(IReadOnlyDictionary<string, string> headers, string cookie) =>
        headers.TryGetValue(SetCookie, out var cookies)
        && $", {cookies}".Contains($", {cookie}", StringComparison.OrdinalIgnoreCase);
}

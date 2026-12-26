using Crawlstone.Engine.Features;

namespace Crawlstone.Playground.Addresses;

// One draft field in the page's address: Write gives null for the default, Read ignores text it can't use
internal sealed record DraftField<TDraft>(
    string Name,
    Func<TDraft, string?> Write,
    Action<TDraft, string> Read,
    // Whether it sits under "More options", where the page counts the set fields so that none goes unnoticed
    bool IsMore = false
);

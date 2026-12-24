using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Addresses;

/// <summary>
/// How one field of a draft stands in the page's address: `Write` gives null for the default, `Read` leaves the draft
/// alone when it can't use the text. A field under "More options" is one people would otherwise not see set.
/// </summary>
internal sealed record DraftField<TDraft>(
    string Name,
    Func<TDraft, string?> Write,
    Action<TDraft, string> Read,
    bool IsMore = false
);

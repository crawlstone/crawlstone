
namespace Crawlstone.Dashboard.Playground.Addresses;

// One draft field in the page's address: Write gives null for the default, Read ignores text it can't use
internal sealed record DraftField<TDraft>(
    string Name,
    Func<TDraft, string?> Write,
    Action<TDraft, string> Read,
    // Back to the default
    Action<TDraft> Reset,
    // Whether it sits under "Options", where the page counts the set fields so that none goes unnoticed
    bool IsOption = false
);

namespace Crawlstone.Ui.Primitives;

/// <summary>
/// The meaning a state color carries; each maps to the semantic token of the same name.
/// </summary>
public enum Tone
{
    Neutral,
    Info,
    Success,
    Warning,
    Danger,

    /// <summary>
    /// The brand's amber, for small accents such as an unread or live dot.
    /// </summary>
    Signal
}

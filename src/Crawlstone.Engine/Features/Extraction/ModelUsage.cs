namespace Crawlstone.Engine.Features.Extraction;

/// <summary>
/// The tokens of every call an answer took, as the provider counted them.
/// </summary>
/// <param name="Input">Tokens the model read, 0 when the provider does not say.</param>
/// <param name="Output">Tokens the model wrote, 0 when the provider does not say.</param>
public sealed record ModelUsage(long Input, long Output)
{
    /// <summary>
    /// The usage of an answer that took no call.
    /// </summary>
    public static ModelUsage None { get; } = new(0, 0);

    public ModelUsage Plus(ModelUsage other) => new(Input + other.Input, Output + other.Output);
}

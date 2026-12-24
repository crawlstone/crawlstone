namespace Crawlstone.Engine.Features.Extraction;

/// <summary>The tokens of every call an answer took, as the provider counted them; zero when it doesn't say.</summary>
public sealed record ModelUsage(long Input, long Output)
{
    public static ModelUsage None { get; } = new(0, 0);

    public ModelUsage Plus(ModelUsage other) => new(Input + other.Input, Output + other.Output);
}

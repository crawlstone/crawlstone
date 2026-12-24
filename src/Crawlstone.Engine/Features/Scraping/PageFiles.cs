namespace Crawlstone.Engine.Features.Scraping;

internal sealed record PageFiles(BlobLink? Screenshot, ActionOutputs? Actions)
{
    public static PageFiles None { get; } = new(Screenshot: null, Actions: null);
}

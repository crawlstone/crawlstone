using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Scrape.Files;

internal sealed record PageFiles(BlobLink? Screenshot, ActionOutputs? Actions)
{
    public static PageFiles None { get; } = new(Screenshot: null, Actions: null);
}

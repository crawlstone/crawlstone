namespace Crawlstone.Engine.Firecrawl.Jobs;

// The one message both SDKs read counts and documents from; a `document` has no counts
internal sealed record CompatJobMessage(CompatJobStatus Data)
{
    public string Type => "catchup";
}

using OpenTelemetry;

namespace Crawlstone.Engine.Features.Activity;

// Takes the tokens of `/files` links out of every span before an exporter sees it
internal sealed class FileTokenRedaction : BaseProcessor<System.Diagnostics.Activity>
{
    public override void OnEnd(System.Diagnostics.Activity data)
    {
        data.DisplayName = FileTokens.Redact(data.DisplayName);

        // A copy, since writing a tag changes what is being read
        foreach (var (name, value) in data.TagObjects.ToList())
        {
            if (value is not string text) continue;

            var redacted = FileTokens.Redact(text);
            if (redacted != text) data.SetTag(name, redacted);
        }
    }
}

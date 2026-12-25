namespace Crawlstone.Engine.Features.Jobs.Webhooks;

public sealed class WebhooksOptions
{
    public const string Section = "Crawlstone:Webhooks";

    // Signs every delivery; without one they wait, so `WebhookSecret` makes it at the first start
    public string SigningSecret { get; set; } = "";

    // Whether a webhook may go to an address without encryption
    public bool AllowHttp { get; set; } = true;
}

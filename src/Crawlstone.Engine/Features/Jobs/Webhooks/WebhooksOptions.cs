using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

[RuntimeSettings("Webhooks", Order = 90)]
public sealed class WebhooksOptions
{
    // Crawlstone makes one at its first start, see `WebhookSecret`
    [Setting(
        "Signing secret",
        "Signs every delivery, so its receiver knows that it comes from Crawlstone. Without one the webhooks wait.",
        Secret = true)]
    public string SigningSecret { get; set; } = "";

    [Setting("Allow http", "Whether a webhook may go to an address without encryption.")]
    public bool AllowHttp { get; set; } = true;
}

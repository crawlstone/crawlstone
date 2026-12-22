using System.ComponentModel.DataAnnotations;
using Flint.Infrastructure.Settings;

namespace Flint.Features.Jobs.Webhooks;

[RuntimeSettings("Webhooks", Order = 90)]
public sealed class WebhooksOptions
{
    // Flint makes one at its first start, see `WebhookSecret`
    [Setting(
        "Signing secret",
        "Signs every delivery, so its receiver knows that it comes from Flint. Without one the webhooks wait.",
        Secret = true)]
    [RegularExpression(@"(\S{16,})?", ErrorMessage = "The secret needs 16 characters or more, without spaces.")]
    public string SigningSecret { get; set; } = "";

    [Setting("Allow http", "Whether a webhook may go to an address without encryption.")]
    public bool AllowHttp { get; set; } = true;
}

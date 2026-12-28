using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Jobs.Webhooks;

/// <summary>
/// <see cref="WebhooksOptions"/> as the dashboard edits them.
/// The secret stands alone, so that no other change comes between a rotation and the revision it goes with.
/// </summary>
public static class WebhooksSections
{
    public static EditableSection Deliveries { get; } = new(
        WebhooksOptions.Section,
        "Webhooks",
        [
            new(
                Name: nameof(WebhooksOptions.AllowHttp),
                Label: "Allow http",
                Help: "Whether a webhook may go to an address without encryption.")
        ])
    {
        Description = "Where jobs may report to while they run."
    };

    public static EditableSection Secret { get; } = new(
        WebhooksOptions.Section,
        "Webhooks",
        [
            new(
                Name: nameof(WebhooksOptions.SigningSecret),
                Label: "Signing secret",
                Help: "Signs every delivery, so its receiver knows that it comes from Crawlstone.",
                IsSecret: true)
        ]);
}

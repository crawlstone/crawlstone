using System.Security.Cryptography;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// Makes the secret that signs the deliveries: the first one when Crawlstone starts without any.
/// </summary>
public sealed class WebhookSecret(ISettingsEditor settings, ILogger<WebhookSecret> logger)
    : IHostedService, ISecretRotation
{
    private const int Length = 64;

    private static readonly Caller Crawlstone = new(CallerKind.User, null, "Crawlstone");

    public string Section => Settings.Name;

    private EditableSection Settings =>
        settings.Sections.Single(section => section.Key == WebhooksOptions.Section);

    public async Task<RotatedSecret?> RotateAsync(
        int expectedRevision, Caller by, CancellationToken cancellationToken)
    {
        var secret = RandomNumberGenerator.GetHexString(Length, lowercase: true);
        var values = new Dictionary<string, string?>
        {
            [nameof(WebhooksOptions.SigningSecret)] = secret
        };

        var result = await settings.SaveAsync(Settings, values, expectedRevision, by, cancellationToken);

        return result.Outcome is SettingOutcome.Saved
            ? new RotatedSecret(secret, result.Revision)
            : null;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var state = await settings.ReadAsync(Settings, cancellationToken);

        // One that can't be read may be back with its key, and every receiver knows it
        if (state.Settings.Single().IsSet || state.Problem is not null) return;

        // Another instance that starts now may be faster, whose secret is as good
        var secret = await RotateAsync(state.Revision, Crawlstone, cancellationToken);
        if (secret is not null) logger.LogInformation("Made a secret that signs the webhooks");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

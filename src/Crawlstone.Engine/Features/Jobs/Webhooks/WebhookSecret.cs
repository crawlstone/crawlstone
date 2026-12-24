using System.Security.Cryptography;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>Makes the secret that signs the deliveries: the first one when Crawlstone starts without any.</summary>
public sealed class WebhookSecret(RuntimeSettings settings, ILogger<WebhookSecret> logger)
    : IHostedService, ISecretRotation
{
    public const string Path = $"Webhooks:{nameof(WebhooksOptions.SigningSecret)}";

    private const int Length = 64;

    private static readonly Caller Crawlstone = new(CallerKind.User, null, "Crawlstone");

    public string SettingPath => Path;

    public async Task<RotatedSecret?> RotateAsync(
        int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        var secret = RandomNumberGenerator.GetHexString(Length, lowercase: true);
        var result = await settings.ChangeAsync(Path, secret, expectedVersion, by, cancellationToken);

        return result.SavedVersion is { } version
            ? new RotatedSecret(secret, version)
            : null;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var state = settings.Get(Path);

        // One that can't be read may be back with its key, and every receiver knows it
        if (state.IsSet || state.Problem is not null) return;

        // Another instance that starts now may be faster, whose secret is as good
        var secret = await RotateAsync(state.Version, Crawlstone, cancellationToken);
        if (secret is not null) logger.LogInformation("Made a secret that signs the webhooks");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

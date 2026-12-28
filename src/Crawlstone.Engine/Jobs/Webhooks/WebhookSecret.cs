using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Jobs.Webhooks;

/// <summary>
/// Makes the secret that signs the deliveries, the first one when Crawlstone starts without any, and those of the keys.
/// </summary>
public sealed class WebhookSecret(
    ISettingsEditor settings, IOptionsMonitor<WebhooksOptions> options, ILogger<WebhookSecret> logger)
    : IHostedService, ISecretRotation
{
    private const int Length = 64;

    private static readonly Caller Crawlstone = new(CallerKind.User, null, "Crawlstone");

    public EditableSection Section => WebhooksSections.Secret;

    /// <summary>
    /// The secret of an API key: the HMAC-SHA256 of its id, keyed with the main secret, as lower-case hex.
    /// The id is written in lower case with hyphens, and both texts count as UTF-8.
    /// It is the same whether or not <see cref="WebhooksOptions.SecretPerKey"/> is on, changes for every key with a new
    /// main secret, and is <c>null</c> while there is no main secret.
    /// </summary>
    public string? Of(Guid keyId) => Of(options.CurrentValue.SigningSecret, keyId);

    internal static string? Of(string mainSecret, Guid keyId)
    {
        // An empty secret makes one too, and anyone could do the same
        if (mainSecret.Length == 0) return null;

        var id = keyId.ToString("D");
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(mainSecret), Encoding.UTF8.GetBytes(id));

        return Convert.ToHexStringLower(hash);
    }

    public async Task<RotatedSecret?> RotateAsync(
        int expectedRevision, Caller by, CancellationToken cancellationToken)
    {
        var secret = RandomNumberGenerator.GetHexString(Length, lowercase: true);
        var values = new Dictionary<string, string?>
        {
            [nameof(WebhooksOptions.SigningSecret)] = secret
        };

        var result = await settings.SaveAsync(Section, values, expectedRevision, by, cancellationToken);

        return result.Outcome is SettingOutcome.Saved
            ? new RotatedSecret(secret, result.Revision)
            : null;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var state = await settings.ReadAsync(Section, cancellationToken);

        // One that can't be read may be back with its key, and every receiver knows it
        if (state.Settings.Single().IsSet || state.Problem is not null) return;

        // Another instance that starts now may be faster, whose secret is as good
        var secret = await RotateAsync(state.Revision, Crawlstone, cancellationToken);
        if (secret is not null) logger.LogInformation("Made a secret that signs the webhooks");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

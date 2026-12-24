namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>When a delivery that failed is tried again.</summary>
internal static class WebhookSchedule
{
    private static readonly TimeSpan[] Delays =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    public static int MostTries => Delays.Length + 1;

    /// <summary>Null when it was tried often enough.</summary>
    public static DateTimeOffset? NextAfter(int tries, DateTimeOffset now) =>
        tries < MostTries
            ? now + Delays[tries - 1]
            : null;
}

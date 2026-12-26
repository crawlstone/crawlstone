namespace Crawlstone.Engine.Features.Jobs.Webhooks;

// When a delivery that failed is tried again
internal static class WebhookSchedule
{
    private static readonly TimeSpan[] Delays =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    public static int MostTries => Delays.Length + 1;

    // Null when it was tried often enough
    public static DateTimeOffset? NextAfter(int tries, DateTimeOffset now) =>
        tries < MostTries
            ? now + Delays[tries - 1]
            : null;
}

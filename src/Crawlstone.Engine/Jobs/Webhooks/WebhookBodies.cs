using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;
using Marten;

namespace Crawlstone.Engine.Jobs.Webhooks;

// Writes the body of a delivery in the shape of the facade that started its job
internal sealed class WebhookBodies(
    IDocumentStore store, JobReader jobs, IEnumerable<IWebhookDocuments> documents)
{
    // Null when the page it is about is gone
    public async Task<byte[]?> WriteAsync(
        Job job, JobWebhook webhook, WebhookDelivery delivery, CancellationToken cancellationToken)
    {
        var page = delivery.PageId is { } pageId
            ? await FindAsync(pageId, cancellationToken)
            : null;
        if (delivery.PageId is not null && page is null) return null;

        object body = job.Facade is JobFacade.Compat
            ? await CompatBodyAsync(job, webhook, delivery, page, cancellationToken)
            : NativeBody(job, webhook, delivery, page);

        return JsonSerializer.SerializeToUtf8Bytes(body, body.GetType(), CrawlstoneJson.Options);
    }

    private async Task<JobPage?> FindAsync(Guid pageId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();

        return await session.LoadAsync<JobPage>(pageId, cancellationToken);
    }

    private static NativeWebhookBody NativeBody(
        Job job, JobWebhook webhook, WebhookDelivery delivery, JobPage? page) =>
        new(
            Id: delivery.Id,
            Type: $"job.{NameOf(delivery.Event)}",
            JobId: job.Id,
            Kind: job.Kind,
            Page: page is null ? null : JobReader.ResultOf(page, content: null),
            Job: page is null ? SummaryAt(job, delivery) : null,
            Metadata: webhook.Metadata,
            CreatedAt: delivery.CreatedAt);

    private async Task<CompatWebhookBody> CompatBodyAsync(
        Job job, JobWebhook webhook, WebhookDelivery delivery, JobPage? page, CancellationToken cancellationToken)
    {
        var kind = job.Kind is JobKind.Crawl ? "crawl" : "batch_scrape";

        // Firecrawl has one event for every end; how it came is in the job's status
        var told = delivery.Event is WebhookEvent.Failed
            ? WebhookEvent.Completed
            : delivery.Event;

        return new CompatWebhookBody(
            Success: page?.Error is null,
            Type: $"{kind}.{NameOf(told)}",
            Id: job.Id,
            WebhookId: delivery.Id,
            Data: page is null ? [] : await DocumentsOfAsync(page, cancellationToken),
            Metadata: webhook.Metadata,
            Error: page?.Error);
    }

    private async Task<IReadOnlyList<object>> DocumentsOfAsync(JobPage page, CancellationToken cancellationToken)
    {
        if (documents.FirstOrDefault() is not { } writer) return [];

        var result = await jobs.ReadResultAsync(page, cancellationToken);

        return [writer.Of(JobReader.ResultOf(page, content: null), result)];
    }

    // The job goes on while the event waits, and its end is none of the start's
    private static JobSummary SummaryAt(Job job, WebhookDelivery delivery)
    {
        var summary = JobReader.SummaryOf(job, progress: null) with
        {
            Total = delivery.Total,
            Completed = delivery.Completed,
            Failed = delivery.Failed
        };

        return delivery.Event is WebhookEvent.Started
            ? summary with
            {
                Status = JobStatus.Running,
                FinishedAt = null,
                ExpiresAt = null,
                Error = null,
                Warnings = []
            }
            : summary;
    }

    private static string NameOf(WebhookEvent webhookEvent) => webhookEvent.ToString().ToLowerInvariant();
}

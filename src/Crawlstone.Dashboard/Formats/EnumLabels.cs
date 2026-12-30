using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;

namespace Crawlstone.Dashboard.Formats;

/// <summary>
/// The words a person reads for every status, rung and error code.
/// </summary>
// So no page prints an enum name
public static class EnumLabels
{
    extension(FetchRung rung)
    {
        public string Label =>
            rung switch
            {
                FetchRung.Http => "Fetched directly",
                FetchRung.Browser => "Rendered in browser",
                FetchRung.ProxyHttp => "Direct through proxy",
                FetchRung.ProxyBrowser => "Browser through proxy",
                _ => "Unknown"
            };
    }

    extension(JobStatus status)
    {
        public string Label =>
            status switch
            {
                JobStatus.Running => "Running",
                JobStatus.Completed => "Completed",
                JobStatus.Failed => "Failed",
                JobStatus.Cancelled => "Cancelled",
                _ => "Unknown"
            };
    }

    extension(JobKind kind)
    {
        public string Label =>
            kind switch
            {
                JobKind.Crawl => "Crawl",
                JobKind.Batch => "Batch scrape",
                _ => "Unknown"
            };
    }

    extension(RequestKind kind)
    {
        public string Label =>
            kind switch
            {
                RequestKind.Scrape => "Scrape",
                RequestKind.Search => "Search",
                RequestKind.Map => "Map",
                RequestKind.Crawl => "Crawl",
                RequestKind.Batch => "Batch scrape",
                RequestKind.JobPage => "Job page",
                RequestKind.Parse => "Parse",
                _ => "Unknown"
            };
    }

    extension(RequestOutcome outcome)
    {
        public string Label =>
            outcome switch
            {
                RequestOutcome.Succeeded => "Succeeded",
                RequestOutcome.Failed => "Failed",
                RequestOutcome.Cancelled => "Cancelled",
                _ => "Unknown"
            };
    }

    extension(CallerKind kind)
    {
        public string Label =>
            kind switch
            {
                CallerKind.ApiKey => "API key",
                CallerKind.User => "Dashboard user",
                CallerKind.Job => "Job",
                _ => "Unknown"
            };
    }

    extension(ErrorCode code)
    {
        public string Label =>
            code switch
            {
                ErrorCode.InvalidRequest => "Invalid request",
                ErrorCode.Unauthorized => "Not signed in",
                ErrorCode.Forbidden => "Not allowed",
                ErrorCode.PaymentRequired => "Payment required",
                ErrorCode.MethodNotAllowed => "Method not allowed",
                ErrorCode.BlockedAddress => "Address is blocked",
                ErrorCode.RobotsDenied => "Disallowed by robots.txt",
                ErrorCode.NotFound => "Not found",
                ErrorCode.Gone => "No longer available",
                ErrorCode.NotCached => "Not in the cache",
                ErrorCode.LockdownMiss => "Not in the cache, in lockdown",
                ErrorCode.IdempotencyConflict => "Idempotency key reused",
                ErrorCode.Conflict => "Already ended",
                ErrorCode.Timeout => "Timed out",
                ErrorCode.TooLarge => "Too large",
                ErrorCode.UnsupportedFile => "File type not supported",
                ErrorCode.Unprocessable => "Couldn't be processed",
                ErrorCode.RateLimited => "Rate limit reached",
                ErrorCode.DnsFailed => "Host name not found",
                ErrorCode.ConnectionFailed => "Connection failed",
                ErrorCode.TlsFailed => "Secure connection failed",
                ErrorCode.LlmUnavailable => "Model unavailable",
                ErrorCode.SearchUnavailable => "Search unavailable",
                ErrorCode.Unavailable => "Restarting",
                ErrorCode.Internal => "Internal error",
                _ => "Unknown"
            };
    }

    extension(AttemptOutcome outcome)
    {
        public string Label =>
            outcome switch
            {
                AttemptOutcome.Ok => "Got the page",
                AttemptOutcome.Blocked => "Blocked",
                AttemptOutcome.Empty => "Empty page",
                AttemptOutcome.Failed => "Failed",
                _ => "Unknown"
            };
    }

    extension(JobPageState state)
    {
        public string Label =>
            state switch
            {
                JobPageState.Pending => "Waiting",
                JobPageState.Dispatched => "Fetching",
                JobPageState.Completed => "Done",
                JobPageState.Failed => "Failed",
                JobPageState.Skipped => "Skipped",
                JobPageState.Cancelled => "Not fetched",
                _ => "Unknown"
            };
    }

    extension(WebhookEvent told)
    {
        public string Label =>
            told switch
            {
                WebhookEvent.Started => "Job started",
                WebhookEvent.Page => "Page",
                WebhookEvent.Completed => "Job completed",
                WebhookEvent.Failed => "Job failed",
                _ => "Unknown"
            };
    }

    extension(WebhookDeliveryState state)
    {
        public string Label =>
            state switch
            {
                WebhookDeliveryState.Pending => "Waiting",
                WebhookDeliveryState.Delivered => "Delivered",
                WebhookDeliveryState.GivenUp => "Given up",
                _ => "Unknown"
            };
    }
}

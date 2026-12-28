using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Scrape.Files;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Jobs.Endpoints;

/// <summary>
/// The pages of a job in order of discovery, with what was scraped when <c>include</c> says <c>content</c>.
/// With <c>state=completed</c> they come in the order they were completed, so a running job only appends to the list.
/// <c>next</c> is null at the end of the list so far; ask for the last part again to see what came since.
/// A list of another state can grow in its middle: read it from the start once the job has ended.
/// </summary>
public static class GetJobPagesEndpoint
{
    public const string Route = "/api/v1/jobs/{id}/pages";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route, OperationId = "listJobPages")]
    public static async Task<ItemPage<JobPageResult>> Get(
        Guid id, [FromQuery] JobPageFilter filter, JobReader jobs, HttpRequest http,
        CancellationToken cancellationToken)
    {
        var pages = await jobs.ListPagesAsync(id, filter, http.HttpContext.User.Caller, cancellationToken);

        return pages with
        {
            Items = [.. pages.Items.Select(WithFiles)]
        };

        JobPageResult WithFiles(JobPageResult page) =>
            page with
            {
                Content = page.Content is null ? null : http.WithFiles(page.Content)
            };
    }
}

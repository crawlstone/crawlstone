using Flint.Features.ApiKeys;
using Flint.Features.Scraping;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Jobs;

/// <summary>The pages of a job in order of discovery, with what was scraped when `include` says `content`.</summary>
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

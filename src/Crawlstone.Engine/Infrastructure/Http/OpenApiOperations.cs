using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Crawlstone.Engine.Infrastructure.Http;

// What Wolverine tells the API explorer, made fit for a reader
internal static class OpenApiOperations
{
    private const string FeaturesPrefix = "Crawlstone.Engine.Features.";

    private const string ProblemType = "application/problem+json";

    public static Task DescribeAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        // Wolverine repeats the verb and the route there
        operation.Summary = null;
        operation.Description = null;

        DescribeFeature(operation, context);
        DescribeFailures(operation);
        OpenAnonymous(operation, context);

        return Task.CompletedTask;
    }

    // `Crawlstone.Engine.Features.Scraping.PostScrapeEndpoint` becomes `Scraping`
    private static void DescribeFeature(OpenApiOperation operation, OpenApiOperationTransformerContext context)
    {
        var tag = operation.Tags?.FirstOrDefault()?.Name;
        if (tag?.StartsWith(FeaturesPrefix, StringComparison.Ordinal) is not true) return;

        var feature = tag[FeaturesPrefix.Length..].Split('.')[0];
        operation.Tags = new HashSet<OpenApiTagReference>
        {
            new(feature, context.Document)
        };
    }

    // Every endpoint fails the same way, and none of them as Wolverine's 404 without a body
    private static void DescribeFailures(OpenApiOperation operation)
    {
        operation.Responses ??= [];
        operation.Responses.Remove("404");
        operation.Responses["default"] = new OpenApiResponse
        {
            Description = "A failure: problem+json, whose `code` says which",
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                [ProblemType] = new OpenApiMediaType()
            }
        };
    }

    private static void OpenAnonymous(OpenApiOperation operation, OpenApiOperationTransformerContext context)
    {
        var isOpen = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
        if (isOpen) operation.Security = [];
    }
}

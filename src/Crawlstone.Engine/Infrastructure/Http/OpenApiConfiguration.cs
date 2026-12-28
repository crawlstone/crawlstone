using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// The native API described at <c>/openapi/v1.json</c>, for whoever has a key to it.
/// </summary>
public static class OpenApiConfiguration
{
    /// <summary>
    /// The name of the OpenAPI document, and of the options a feature configures to describe its types.
    /// </summary>
    public const string Document = "v1";

    public const string Route = $"/openapi/{Document}.json";

    // Without the leading slash, as the API explorer has it
    private const string DescribedRoutes = "api/v1/";

    private const string BearerScheme = "bearer";

    private const string HeaderScheme = "apiKey";

    public static IServiceCollection AddCrawlstoneOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(Document, options =>
        {
            options.ShouldInclude = IsDescribed;
            options.AddSchemaTransformer(OpenApiSchemas.DescribeAsync);
            options.AddOperationTransformer(OpenApiOperations.DescribeAsync);
            options.AddDocumentTransformer((document, _, _) => DescribeAsync(document));
        });

    public static void MapCrawlstoneOpenApi(this WebApplication app) =>
        app
            .MapOpenApi("/openapi/{documentName}.json")
            .RequireAuthorization(Policies.Api);

    // The compat routes are Firecrawl's to describe, and the rest is for the dashboard and the host
    private static bool IsDescribed(ApiDescription endpoint) =>
        endpoint.RelativePath?.StartsWith(DescribedRoutes, StringComparison.Ordinal) is true;

    private static Task DescribeAsync(OpenApiDocument document)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Crawlstone",
            Version = Document
        };

        // The address a request came by, which behind a proxy says nothing
        document.Servers?.Clear();

        // The operations name their feature, these still the classes
        document.Tags?.Clear();

        document.AddComponent<IOpenApiSecurityScheme>(BearerScheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer"
        });

        document.AddComponent<IOpenApiSecurityScheme>(HeaderScheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = "X-Api-Key"
        });

        document.Security = [RequirementOf(document, BearerScheme), RequirementOf(document, HeaderScheme)];

        return Task.CompletedTask;
    }

    private static OpenApiSecurityRequirement RequirementOf(OpenApiDocument document, string scheme) =>
        new()
        {
            [new OpenApiSecuritySchemeReference(scheme, document)] = []
        };
}

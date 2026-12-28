using System.Text.Json.Serialization.Metadata;
using Crawlstone.Engine.Infrastructure.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Crawlstone.Engine.Infrastructure.Http;

// What the generator can't know of Crawlstone's JSON
internal static class OpenApiSchemas
{
    public static Task DescribeAsync(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.JsonPropertyInfo?.CustomConverter is MillisecondsConverter) schema.Type = JsonSchemaType.Integer;

        foreach (var property in context.JsonTypeInfo.Properties.Where(IsOmitted))
        {
            schema.Required?.Remove(property.Name);
        }

        return Task.CompletedTask;
    }

    // Nulls are left out of an answer
    private static bool IsOmitted(JsonPropertyInfo property) => property.IsGetNullable;
}

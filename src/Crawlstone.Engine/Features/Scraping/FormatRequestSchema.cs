using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Crawlstone.Engine.Features.Scraping;

// The generator can't look into the converter, so it describes a list of formats as one of anything
internal static class FormatRequestSchema
{
    private static readonly string Names = string.Join(", ", FormatRequestConverter.Names);

    public static Task DescribeAsync(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var isList = context.JsonTypeInfo.Type.IsAssignableTo(typeof(IEnumerable<FormatRequest>));
        if (isList) schema.Items = FormatSchema();

        return Task.CompletedTask;
    }

    private static OpenApiSchema FormatSchema() =>
        new()
        {
            Type = JsonSchemaType.String | JsonSchemaType.Object,
            Description = $"A name, or an object with it as `type` and the format's options. One of: {Names}."
        };
}

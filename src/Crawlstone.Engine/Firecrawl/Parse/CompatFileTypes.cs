using Microsoft.Net.Http.Headers;

namespace Crawlstone.Engine.Firecrawl.Parse;

// The files the Engine reads, and which of them one is by its name
internal static class CompatFileTypes
{
    private const string PlainText = "text/plain";

    public static IReadOnlyList<CompatFileType> All { get; } =
    [
        new("pdf", [".pdf"], ["application/pdf"]),
        new("docx", [".docx"], ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"]),
        new("xlsx", [".xlsx", ".xlsm"], ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"]),
        new("pptx", [".pptx", ".pptm"], ["application/vnd.openxmlformats-officedocument.presentationml.presentation"]),
        new("html", [".html", ".htm", ".xhtml"], ["text/html", "application/xhtml+xml"]),
        new("csv", [".csv"], ["text/csv"]),
        new("txt", [".txt"], [PlainText]),
        new("md", [".md", ".markdown"], ["text/markdown"]),
        new("json", [".json"], ["application/json"]),
        new("xml", [".xml"], ["application/xml", "text/xml"])
    ];

    // The JavaScript SDK sends any text as `text/plain` and any bytes without a type, so then the name decides
    public static string? ContentTypeOf(string name, string? declared)
    {
        var isType = MediaTypeHeaderValue.TryParse(declared, out var type);
        if (!isType) type = null;
        if (IsTelling(type?.MediaType.Value)) return declared;

        var extension = Path.GetExtension(name);
        var known = All.FirstOrDefault(file => file.Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase));
        if (known is null) return type is null ? null : declared;

        return type is { Charset.Length: > 0 }
            ? $"{known.MimeTypes[0]}; charset={type.Charset}"
            : known.MimeTypes[0];
    }

    private static bool IsTelling(string? type) =>
        type is not (null or PlainText)
        && All.Any(file => file.MimeTypes.Contains(type, StringComparer.OrdinalIgnoreCase));
}

namespace Crawlstone.Engine.Firecrawl.Parse;

/// <summary>
/// The answer to which files can be parsed.
/// </summary>
/// <param name="Success">Always <c>true</c>, since a failure has another shape.</param>
/// <param name="Data">The list, one level down as Firecrawl has it.</param>
public sealed record CompatParseFormats(bool Success, CompatParseFormatsData Data);

/// <summary>
/// The types of files that can be parsed.
/// </summary>
/// <param name="Formats">One entry for each type.</param>
public sealed record CompatParseFormatsData(IReadOnlyList<CompatFileType> Formats);

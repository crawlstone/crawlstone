namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>Why a page is left out of its crawl, with a code beside those of the errors.</summary>
public sealed record PageOmission(string Code, string Message)
{
    public static PageOmission Duplicate { get; } =
        new("duplicate", "It led to an address that another page of this crawl has.");
}

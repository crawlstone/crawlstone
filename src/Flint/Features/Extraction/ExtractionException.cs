using Flint.Infrastructure.Errors;

namespace Flint.Features.Extraction;

/// <summary>A model that let a page down, and what it cost all the same.</summary>
public sealed class ExtractionException(FlintError error, ModelUsage usage) : FlintException(error)
{
    public ModelUsage Usage { get; } = usage;
}

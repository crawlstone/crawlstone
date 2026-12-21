namespace Flint.Infrastructure.Errors;

/// <summary>The one exception services throw on purpose.</summary>
public sealed class FlintException(FlintError error, Exception? inner = null) : Exception(error.Message, inner)
{
    public FlintError Error { get; } = error;
}

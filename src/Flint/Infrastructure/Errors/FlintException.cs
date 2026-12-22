namespace Flint.Infrastructure.Errors;

/// <summary>The one exception services throw on purpose; a feature derives its own to say more.</summary>
public class FlintException(FlintError error, Exception? inner = null) : Exception(error.Message, inner)
{
    public FlintError Error { get; } = error;
}

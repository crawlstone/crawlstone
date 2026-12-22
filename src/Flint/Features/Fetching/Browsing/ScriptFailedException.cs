namespace Flint.Features.Fetching.Browsing;

/// <summary>A caller's script came to no result; `what` goes on from the name of its action.</summary>
internal sealed class ScriptFailedException(string what) : Exception(what);

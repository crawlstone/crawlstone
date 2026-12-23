using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Crawlstone.Components.Secrets;

/// <summary>Knows whether these components render for a browser, one per circuit.</summary>
internal sealed class BrowserLine : CircuitHandler
{
    /// <summary>True once a browser has opened the circuit: it acknowledges each render it has shown.</summary>
    public bool IsOpen { get; private set; }

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        IsOpen = true;
        return Task.CompletedTask;
    }
}

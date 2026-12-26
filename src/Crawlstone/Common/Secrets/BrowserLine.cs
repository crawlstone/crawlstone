using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Crawlstone.Common.Secrets;

// Knows whether these components render for a browser, one per circuit
internal sealed class BrowserLine : CircuitHandler
{
    // True once a browser has opened the circuit: it acknowledges each render it has shown
    public bool IsOpen { get; private set; }

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        IsOpen = true;
        return Task.CompletedTask;
    }
}

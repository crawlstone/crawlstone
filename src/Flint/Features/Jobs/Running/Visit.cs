namespace Flint.Features.Jobs.Running;

/// <summary>A place at a host and a worker, both given back at the latest when it is disposed.</summary>
internal sealed class Visit(IDisposable? turn, IDisposable slot) : IDisposable
{
    /// <summary>Lets the next page have the host, while this one goes on with what it got there.</summary>
    public void LeaveHost() => turn?.Dispose();

    public void Dispose()
    {
        turn?.Dispose();
        slot.Dispose();
    }
}

using Microsoft.JSInterop;

namespace Crawlstone.Components.Ui.Primitives;

/// <summary>What wwwroot/js/pointer.js calls on a list whose options the pointer highlights.</summary>
internal sealed class PointerTarget
{
    /// <summary>The pointer is on another option, or on one something else moved the highlight from.</summary>
    public Func<int, string, Task> Over { get; init; } = (_, _) => Task.CompletedTask;

    /// <summary>The pointer left an option for no other one; null when the list keeps its highlight.</summary>
    public Func<int, Task>? Left { get; init; }

    /// <summary>The wheel turned over a list whose last move came from the keyboard.</summary>
    public Func<Task> Wheeled { get; init; } = () => Task.CompletedTask;

    [JSInvokable]
    public Task PointerOverAsync(int option, string pointerType) => Over(option, pointerType);

    [JSInvokable]
    public Task PointerLeftAsync(int option) => Left?.Invoke(option) ?? Task.CompletedTask;

    [JSInvokable]
    public Task WheelAsync() => Wheeled();
}

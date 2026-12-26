using Microsoft.JSInterop;

namespace Crawlstone.Ui.Primitives.Pointer;

// What wwwroot/js/pointer.js calls on a list whose options the pointer highlights
internal sealed class PointerTarget
{
    // The pointer is on another option, or on one something else moved the highlight from
    public Func<int, string, Task> Over { get; init; } = (_, _) => Task.CompletedTask;

    // The pointer left an option for no other one; null when the list keeps its highlight
    public Func<int, Task>? Left { get; init; }

    // The wheel turned over a list whose last move came from the keyboard
    public Func<Task> Wheeled { get; init; } = () => Task.CompletedTask;

    [JSInvokable]
    public Task PointerOverAsync(int option, string pointerType) => Over(option, pointerType);

    [JSInvokable]
    public Task PointerLeftAsync(int option) => Left?.Invoke(option) ?? Task.CompletedTask;

    [JSInvokable]
    public Task WheelAsync() => Wheeled();
}

using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Marks the end of a region's parts: Blazor sets its parameters after those of the children before it, on every
/// render, since it takes a delegate, and it ends the collecting there. It renders nothing.
/// </summary>
internal sealed class PartsEnd : IComponent
{
    internal const string EndParameter = "End";

    // Razor markup finds public components only, so a parent places this one through a fragment
    public static RenderFragment Of(Action end) =>
        builder =>
        {
            builder.OpenComponent<PartsEnd>(0);
            builder.AddComponentParameter(1, EndParameter, end);
            builder.CloseComponent();
        };

    public void Attach(RenderHandle renderHandle)
    {
    }

    public Task SetParametersAsync(ParameterView parameters)
    {
        parameters.GetValueOrDefault<Action>(EndParameter)?.Invoke();
        return Task.CompletedTask;
    }
}

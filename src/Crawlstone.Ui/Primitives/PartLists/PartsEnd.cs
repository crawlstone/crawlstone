using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Primitives.PartLists;

// Ends the collecting of parts: its delegate parameter makes Blazor set it on every render, after its earlier siblings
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

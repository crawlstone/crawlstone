using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Tests.Testing.Components;

namespace Crawlstone.Tests.Components.Ui.Primitives.Support;

// Each owner and its part as a page's markup writes them, every part named and shown by one name
public static class PartsMarkup
{
    public static RenderFragment Owner(PartsOwner owner, string label, RenderFragment parts) =>
        owner switch
        {
            PartsOwner.DataTable => builder => TableOf(builder, label, parts),
            _ => throw new ArgumentOutOfRangeException(nameof(owner), owner, null)
        };

    public static RenderFragment Part(PartsOwner owner, string name) => builder => PartOf(builder, owner, name, null);

    // Every name a part, in order, each at a place of its own; a null name leaves its place empty, as an @if does
    public static RenderFragment Parts(PartsOwner owner, IReadOnlyList<string?> names) =>
        builder =>
        {
            for (var place = 0; place < names.Count; place++)
            {
                if (names[place] is { } name) builder.AddContent(place, Part(owner, name));
            }
        };

    // The parts as an @foreach with an @key on each writes them: siblings Blazor moves when their order changes
    public static RenderFragment KeyedParts(PartsOwner owner, IReadOnlyList<string> names) =>
        builder =>
        {
            foreach (var name in names)
            {
                PartOf(builder, owner, name, key: name);
            }
        };

    // The part inside another component, which renders it as the test says and reports to it
    public static RenderFragment Wrapped(
        RenderFragment part,
        WrapperRendering rendering,
        Task? loading = null,
        Action? created = null,
        EventCallback loaded = default,
        Action<PartWrapper>? registered = null) =>
        builder =>
        {
            builder.OpenComponent<PartWrapper>(0);
            builder.AddComponentParameter(1, nameof(PartWrapper.Rendering), rendering);
            builder.AddComponentParameter(2, nameof(PartWrapper.Loading), loading ?? Task.CompletedTask);
            builder.AddComponentParameter(3, nameof(PartWrapper.Created), created);
            builder.AddComponentParameter(4, nameof(PartWrapper.Loaded), loaded);
            builder.AddComponentParameter(5, nameof(PartWrapper.Registered), registered);
            builder.AddComponentParameter(6, nameof(PartWrapper.ChildContent), part);
            builder.CloseComponent();
        };

    private static void PartOf(RenderTreeBuilder builder, PartsOwner owner, string name, string? key)
    {
        switch (owner)
        {
            case PartsOwner.DataTable:
                ColumnOf(builder, name, key);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(owner), owner, null);
        }
    }

    // The table's one row is its label
    private static void TableOf(RenderTreeBuilder builder, string label, RenderFragment parts)
    {
        builder.OpenComponent<DataTable<string>>(0);
        builder.AddComponentParameter(1, nameof(DataTable<>.Label), label);
        builder.AddComponentParameter(2, nameof(DataTable<>.Items), (IReadOnlyList<string>)[label]);
        builder.AddComponentParameter(3, nameof(DataTable<>.Columns), parts);
        builder.CloseComponent();
    }

    private static void ColumnOf(RenderTreeBuilder builder, string name, string? key)
    {
        builder.OpenComponent<DataTableColumn<string>>(0);
        if (key is not null) builder.SetKey(key);
        builder.AddComponentParameter(1, nameof(DataTableColumn<>.Title), name);
        builder.AddComponentParameter(2, nameof(DataTableColumn<>.Value), (Func<string, object?>)(row => row));
        builder.CloseComponent();
    }
}

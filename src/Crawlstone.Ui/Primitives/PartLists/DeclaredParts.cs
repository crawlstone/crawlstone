using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Ui.Primitives.PartLists;

// The parts a parent's markup holds, in markup order, read from the frames of its region
internal sealed class DeclaredParts<TPart>(string parent, Action<IReadOnlyList<TPart>>? check = null)
    where TPart : class
{
    private readonly List<TPart> _parts = [];

    // The parts whose parameters Blazor set in this render of the region, each of which its frames must hold
    private readonly HashSet<TPart> _declared = [];

    // From the region's top to its end marker, while Blazor sets the region's direct children's parameters
    private bool _collecting;

    public IReadOnlyList<TPart> All => _parts;

    // Rendered by the CascadingValue, so the builder holds that component's frames: the parts and the end marker
    public RenderFragment Region(RenderFragment? content) =>
        builder =>
        {
            StartCollecting();
            AddContent(builder, content);
            builder.AddContent(1, PartsEnd.Of(() => EndCollecting(builder)));
        };

    public void Declare(TPart part)
    {
        if (!_collecting) throw new InvalidOperationException(MisplacedMessage(part));

        _declared.Add(part);
    }

    private void StartCollecting()
    {
        _declared.Clear();
        _collecting = true;
    }

    // Content that throws ends the region there, so no part declares into a region that never reaches its end
    private void AddContent(RenderTreeBuilder builder, RenderFragment? content)
    {
        try
        {
            builder.AddContent(0, content);
        }
        catch
        {
            _collecting = false;
            throw;
        }
    }

    private void EndCollecting(RenderTreeBuilder region)
    {
        _collecting = false;
        _parts.Clear();
        _parts.AddRange(PartsIn(region.GetFrames()));

        var missing = _declared.FirstOrDefault(part => !_parts.Contains(part));
        if (missing is not null) throw new PartsUnreadableException(parent, missing.GetType());

        check?.Invoke(_parts);
    }

    private string MisplacedMessage(TPart part) =>
        $"A {part.GetType().Name} sits inside another component, so its place among the others is unknown; put it "
        + $"directly inside {parent}. An @if or @foreach around it is fine.";

    // Set-parameter order is not markup order after a keyed move; these frames are read only while Blazor diffs them
    [SuppressMessage(
        "Usage",
        "BL0006:Do not use RenderTree types",
        Justification = "The region's own frames are the only record of its markup order after a keyed move")]
    private static IEnumerable<TPart> PartsIn(ArrayRange<RenderTreeFrame> frames) =>
        frames.Array
            .Take(frames.Count)
            .Where(frame => frame.FrameType == RenderTreeFrameType.Component)
            .Select(frame => frame.Component)
            .OfType<TPart>();
}

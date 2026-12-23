using System.Diagnostics.CodeAnalysis;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Primitives.Support;
using Crawlstone.Tests.Testing.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using static Crawlstone.Tests.Components.Ui.Primitives.Support.PartsMarkup;

namespace Crawlstone.Tests.Components.Ui.Primitives;

// Every owner that collects the parts its markup holds: they show in markup order, or the render fails
public class DeclaredPartsTests : PrimitivesTestBase
{
    // The message a part inside a component of its own fails with, which names the fix
    private const string MisplacedPart = "*put it directly inside*";

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public void Given_A_Hundred_Parts_They_Show_In_Markup_Order(PartsOwner owner)
    {
        // Act
        var cut = RenderParts(owner, _ => Parts(owner, Primitives.ManyPartNames));

        // Assert
        cut.PartNames().Should().Equal(Primitives.ManyPartNames);
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public void Given_The_Middle_Part_Toggled_Twenty_Times_It_Takes_Its_Place_Each_Time(PartsOwner owner)
    {
        // Arrange
        var names = Primitives.PartNames;
        var shown = new List<IReadOnlyList<string>>();
        var without = Parts(owner, [names[0], null, names[2]]);
        var with = Parts(owner, names);
        var cut = RenderParts(owner, _ => without);

        // Act
        for (var toggle = 0; toggle < 20; toggle++)
        {
            var parts = toggle % 2 == 0 ? with : without;
            cut.Render(page => page.Add(parameter => parameter.Parts, _ => parts));
            shown.Add(cut.PartNames());
        }

        // Assert
        shown.Should().BeEquivalentTo(
            Enumerable.Range(0, 20).Select(toggle => toggle % 2 == 0 ? names : [names[0], names[2]]),
            options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public void Given_Keyed_Parts_Reversed_Then_Two_Swapped_They_Show_In_The_New_Order_Each_Time(PartsOwner owner)
    {
        // Arrange
        var names = Primitives.FivePartNames;
        IReadOnlyList<string> reversed = [.. names.Reverse()];
        IReadOnlyList<string> swapped = [reversed[1], reversed[0], .. reversed.Skip(2)];
        var shown = new List<IReadOnlyList<string>>();
        var cut = RenderParts(owner, _ => KeyedParts(owner, names));

        // Act
        foreach (var order in new[] { reversed, swapped })
        {
            cut.Render(page => page.Add(parameter => parameter.Parts, _ => KeyedParts(owner, order)));
            shown.Add(cut.PartNames());
        }

        // Assert
        shown.Should().BeEquivalentTo([reversed, swapped], options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData(PartsOwner.DataTable, WrapperRendering.AtOnce)]
    [InlineData(PartsOwner.DataTable, WrapperRendering.AfterFirstRender)]
    public void Given_A_Part_Inside_A_Wrapper_The_Render_Fails_Naming_The_Fix(
        PartsOwner owner, WrapperRendering rendering)
    {
        // Arrange
        var names = Primitives.PartNames;
        var wrapped = Wrapped(Part(owner, names[1]), rendering);

        // Act
        var render = () => RenderParts(owner, _ => AtPlaces(Part(owner, names[0]), wrapped, Part(owner, names[2])));

        // Assert
        render.Should().Throw<InvalidOperationException>().WithMessage(MisplacedPart);
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public async Task Given_A_Wrapper_That_Shows_Its_Part_After_A_Load_The_Render_Fails_Instead_Of_Misplacing_It(
        PartsOwner owner)
    {
        // Arrange
        var names = Primitives.PartNames;
        var loading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var wrapped = Wrapped(Part(owner, names[1]), WrapperRendering.AfterLoading, loading.Task);

        var cut = RenderParts(owner, _ => AtPlaces(Part(owner, names[0]), wrapped, Part(owner, names[2])));

        // Act
        loading.SetResult();
        var showing = () => cut.WaitForStateAsync(() => cut.PartNames().Count == names.Count, Timeouts.Render);

        // Assert
        await showing.Should().ThrowAsync<InvalidOperationException>().WithMessage(MisplacedPart);

        cut.PartNames().Should().Equal(names[0], names[2]);
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public async Task Given_Nested_Wrappers_That_Load_The_Render_Fails_With_Each_Wrapper_Created_Once(PartsOwner owner)
    {
        // Arrange
        var names = Primitives.PartNames;
        var innerCreations = 0;
        var outerCreations = 0;
        var loading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var inner = Wrapped(
            Part(owner, names[1]),
            WrapperRendering.AfterLoading,
            loading.Task,
            created: () => innerCreations++);

        var outer = Wrapped(inner, WrapperRendering.AfterLoading, loading.Task, created: () => outerCreations++);
        var cut = RenderParts(owner, _ => AtPlaces(Part(owner, names[0]), outer, Part(owner, names[2])));

        // Act
        loading.SetResult();
        var showing = () => cut.WaitForStateAsync(() => cut.PartNames().Count == names.Count, Timeouts.Render);

        // Assert
        await showing.Should().ThrowAsync<InvalidOperationException>().WithMessage(MisplacedPart);
        innerCreations.Should().Be(1);
        outerCreations.Should().Be(1);
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public async Task Given_A_Loading_Wrapper_That_Tells_The_Page_The_Render_Fails_And_The_Page_Renders_Once_More(
        PartsOwner owner)
    {
        // Arrange
        var names = Primitives.PartNames;
        var loading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var cut = RenderParts(owner, page => AtPlaces(
            Part(owner, names[0]),
            Wrapped(Part(owner, names[1]), WrapperRendering.AfterLoading, loading.Task, loaded: page.Loaded),
            Part(owner, names[2])));

        // Act
        loading.SetResult();
        var showing = () => cut.WaitForStateAsync(() => cut.PartNames().Count == names.Count, Timeouts.Render);

        // Assert
        await showing.Should().ThrowAsync<InvalidOperationException>().WithMessage(MisplacedPart);

        cut.Instance.Renders.Should().Be(2);
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public async Task Given_A_Page_Rendered_Thirty_Times_While_A_Wrapper_Loads_The_Render_Fails_Once_It_Shows(
        PartsOwner owner)
    {
        // Arrange
        var names = Primitives.PartNames;
        var loading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var wrapped = Wrapped(Part(owner, names[1]), WrapperRendering.AfterLoading, loading.Task);

        var cut = RenderParts(owner, _ => AtPlaces(Part(owner, names[0]), wrapped, Part(owner, names[2])));

        for (var render = 0; render < 30; render++)
        {
            cut.Render(page => page.Add(parameter => parameter.Label, Primitives.OwnerLabel));
        }

        // Act
        loading.SetResult();
        var showing = () => cut.WaitForStateAsync(() => cut.PartNames().Count == names.Count, Timeouts.Render);

        // Assert
        await showing.Should().ThrowAsync<InvalidOperationException>().WithMessage(MisplacedPart);

        cut.Instance.Renders.Should().Be(31);
    }

    [Theory]
    [InlineData(PartsOwner.DataTable)]
    public async Task Given_A_Wrapper_That_Shows_Its_Part_On_A_Click_The_First_Click_Fails_Instead_Of_Doing_Nothing(
        PartsOwner owner)
    {
        // Arrange
        var names = Primitives.PartNames;
        PartWrapper? clicked = null;
        var wrapped = Wrapped(Part(owner, names[1]), WrapperRendering.OnShow, registered: wrapper => clicked = wrapper);
        var cut = RenderParts(owner, _ => AtPlaces(Part(owner, names[0]), wrapped, Part(owner, names[2])));

        // Act
        await cut.InvokeAsync(clicked!.Show);
        var showing = () => cut.WaitForStateAsync(() => cut.PartNames().Count == names.Count, Timeouts.Render);

        // Assert
        await showing.Should().ThrowAsync<InvalidOperationException>().WithMessage(MisplacedPart);
    }

    [Fact]
    public void Given_A_Declared_Part_Missing_From_The_Region_s_Frames_The_Region_Throws_PartsUnreadableException()
    {
        // Arrange
        var parts = new DeclaredParts<string>(Primitives.OwnerLabel);
        var builder = new RenderTreeBuilder();
        parts.Region(_ => parts.Declare(Primitives.PartNames[0]))(builder);

        // Act
        var ending = EndOf(builder);

        // Assert
        ending.Should().Throw<PartsUnreadableException>().WithMessage($"{Primitives.OwnerLabel} could not find*");
    }

    [Fact]
    public void Given_Content_That_Threw_Partway_A_Part_Declared_Afterwards_Throws_As_Misplaced()
    {
        // Arrange
        var parts = new DeclaredParts<string>(Primitives.OwnerLabel);
        var builder = new RenderTreeBuilder();
        var region = () => parts.Region(_ => throw new FormatException())(builder);
        region.Should().Throw<FormatException>();

        // Act
        var declaring = () => parts.Declare(Primitives.PartNames[0]);

        // Assert
        declaring.Should().Throw<InvalidOperationException>().WithMessage(MisplacedPart);
    }

    // What the region's end marker runs once Blazor sets its parameters, here with no renderer to fill the frames
    [SuppressMessage(
        "Usage",
        "BL0006:Do not use RenderTree types",
        Justification = "The test stands in for the renderer, which hands the end marker its parameters")]
    private static Action EndOf(RenderTreeBuilder region) =>
        region
            .GetFrames()
            .Array
            .Where(frame => frame.FrameType == RenderTreeFrameType.Attribute)
            .Where(frame => frame.AttributeName == PartsEnd.EndParameter)
            .Select(frame => (Action)frame.AttributeValue)
            .First();
}

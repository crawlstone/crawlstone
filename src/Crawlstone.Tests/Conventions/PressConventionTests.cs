using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

// An action runs once and a focus never ends the circuit, since the components of Components/Ui see to both
public class PressConventionTests : UnitTestBase
{
    [Fact]
    public void No_Page_Handles_The_Submit_Of_A_Raw_Form()
    {
        // Act
        var violations = Presses.RawForms().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void No_Page_Handles_A_Press_Itself()
    {
        // Act
        var violations = Presses.RawClicks().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
        Presses.IsExemptionUsed.Should().BeTrue();
    }

    [Fact]
    public void No_Submit_Button_Of_A_Page_Takes_A_Click()
    {
        // Act
        var violations = Presses.SubmitClicks().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_File_That_Keeps_A_Submit_Click_Still_Has_One()
    {
        // Act
        var gone = Presses.SubmitClicksGone().ToList();

        // Assert
        gone.Should().BeEmpty(Listings.Of(gone));
    }

    [Fact]
    public void Nothing_Focuses_An_Element_That_May_Be_Gone_Directly()
    {
        // Act
        var violations = Presses.DirectFocusCalls().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Theory]
    [InlineData("<form @onsubmit=\"SaveAsync\">")]
    [InlineData("<form id=\"key\" title=\"a > b\"\n      @onsubmit='() => SaveAsync()' novalidate>")]
    [InlineData("<form class=\"@Css(\"a > b\")\" @onsubmit=\"SaveAsync\">")]
    [InlineData("<Card @onsubmit=\"SaveAsync\">")]
    [InlineData("<EditForm Model=\"_key\">")]
    public void Given_A_Handled_Form_It_Is_Found(string markup)
    {
        // Act
        var lines = Presses.FormLines(markup);

        // Assert
        lines.Should().Equal(1);
    }

    [Theory]
    [InlineData("<form method=\"post\" action=\"/sign-out\">")]
    [InlineData("<Form OnSubmit=\"SaveAsync\">")]
    [InlineData("@* <form @onsubmit=\"SaveAsync\"> *@")]
    public void Given_Another_Form_Nothing_Is_Found(string markup)
    {
        // Act
        var lines = Presses.FormLines(markup);

        // Assert
        lines.Should().BeEmpty();
    }

    [Theory]
    [InlineData("<button type=\"button\" @onclick=\"Open\">")]
    [InlineData("<button class=\"row\" title=\"@(a > b)\"\n        @onclick=\"() => Open(row)\">")]
    [InlineData("<div role=\"button\" @onclick=\"Open\">")]
    [InlineData("<a href=\"#\" @onclick='Open'>")]
    [InlineData("<button onclick=\"@Open\">")]
    [InlineData("<Card @onclick=\"DeleteAsync\">")]
    [InlineData("<Button @onclick=\"Open\">")]
    [InlineData("<div @onmousedown=\"Open\">")]
    [InlineData("<div @onmouseup=\"Open\">")]
    [InlineData("<div @onpointerdown=\"Open\">")]
    [InlineData("<div @onpointerup=\"Open\">")]
    [InlineData("<div @ondblclick=\"Open\">")]
    [InlineData("<div @ontouchstart=\"Open\">")]
    [InlineData("<div @ontouchend=\"Open\">")]
    [InlineData("<div class=\"@Css(\"a > b\")\" @onclick=\"Open\">")]
    [InlineData("<div class=\"@Css(\"a) > b\", (1))\" @onclick=\"Open\">")]
    [InlineData("<div title=\"a@b (c\" @onclick=\"Open\">")]
    [InlineData("<div hidden data-row=5 @onclick=\"Open\" />")]
    public void Given_A_Press_It_Is_Found(string markup)
    {
        // Act
        var lines = Presses.ClickLines(markup);

        // Assert
        lines.Should().Equal(1);
    }

    [Theory]
    [InlineData("<Button OnClick=\"Open\">")]
    [InlineData("<button type=\"button\" onclick=\"location.reload()\">")]
    [InlineData("<div @onclick:stopPropagation>")]
    [InlineData("<div title=\"@onclick='Open'\">")]
    [InlineData("<div>@onclick=\"Open\"</div>")]
    [InlineData("@* <div @onclick=\"Open\"> *@")]
    public void Given_No_Press_Nothing_Is_Found(string markup)
    {
        // Act
        var lines = Presses.ClickLines(markup);

        // Assert
        lines.Should().BeEmpty();
    }

    [Theory]
    [InlineData("<Button Type=\"ButtonType.Submit\" OnClick=\"Save\">")]
    [InlineData("<Button OnClick=\"args => _twice = args.Detail > 1\"\n        Type=\"@ButtonType.Submit\">")]
    [InlineData("<IconButton Type=\"ButtonType.Submit\" OnClick=\"Save\" />")]
    public void Given_A_Submit_Button_With_A_Click_It_Is_Found(string markup)
    {
        // Act
        var lines = Presses.SubmitClickLines(markup);

        // Assert
        lines.Should().Equal(1);
    }

    [Theory]
    [InlineData("<Button Type=\"ButtonType.Submit\" form=\"key\">")]
    [InlineData("<Button OnClick=\"Save\">")]
    [InlineData("<Button Type=\"ButtonType.Submit\">Save</Button><Button OnClick=\"Close\">")]
    public void Given_Another_Button_Nothing_Is_Found(string markup)
    {
        // Act
        var lines = Presses.SubmitClickLines(markup);

        // Assert
        lines.Should().BeEmpty();
    }

    [Theory]
    [InlineData("private ElementReference _box; Task GoAsync() => _box.FocusAsync();")]
    [InlineData("private ElementReference? _box; Task GoAsync() => _box?.FocusAsync(true);")]
    [InlineData("Dictionary<int, ElementReference> _rows = []; Task GoAsync() => _rows[KeyOf(_ids[0])].FocusAsync();")]
    [InlineData("Dictionary<int, ElementReference> _rows = []; if (_rows.TryGetValue(1, out var row)) row.FocusAsync();")]
    [InlineData("Task GoAsync(ElementReference box) => box.FocusAsync();")]
    [InlineData("Task GoAsync() => item.TabElement.FocusAsync();")]
    public void Given_A_Direct_Focus_Call_It_Is_Found(string code)
    {
        // Act
        var lines = Presses.FocusLines(code, offered: ["TabElement"]);

        // Assert
        lines.Should().Equal(1);
    }

    [Theory]
    [InlineData("private ElementReference _box; Task GoAsync() => _box.FocusIfRenderedAsync();")]
    [InlineData("private Button? _save; Task GoAsync() => _save.FocusAsync();")]
    public void Given_Another_Focus_Call_Nothing_Is_Found(string code)
    {
        // Act
        var lines = Presses.FocusLines(code, offered: []);

        // Assert
        lines.Should().BeEmpty();
    }
}

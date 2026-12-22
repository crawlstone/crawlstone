using Flint.Tests.Conventions.Support;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions;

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
    public void No_Page_Handles_The_Click_Of_A_Raw_Element()
    {
        // Act
        var violations = Presses.RawClicks().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
        Presses.IsExemptionUsed.Should().BeTrue();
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
    public void Given_A_Clicked_Element_It_Is_Found(string markup)
    {
        // Act
        var lines = Presses.ClickLines(markup);

        // Assert
        lines.Should().Equal(1);
    }

    [Theory]
    [InlineData("<Button OnClick=\"Open\">")]
    [InlineData("<Button @onclick=\"Open\">")]
    [InlineData("<button type=\"button\" onclick=\"location.reload()\">")]
    [InlineData("<div @onclick:stopPropagation>")]
    [InlineData("<div><Button @onclick=\"Open\">")]
    public void Given_Another_Element_Nothing_Is_Found(string markup)
    {
        // Act
        var lines = Presses.ClickLines(markup);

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

using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Tests.Scrape;

// Jobs keep their request in Postgres, whose jsonb reorders the keys a `type` stands among
[Collection(nameof(AppTestCollection))]
public class ScrapeRequestStorageTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_A_Stored_Format_With_A_List_It_Is_Read_Back()
    {
        // Arrange
        var asked = new AttributeSelector { Selector = "a", Attribute = "id" };
        var options = new ScrapeOptions { Formats = [new AttributesFormat { Selectors = [asked] }] };
        await using var session = NewSession();

        // Act
        session.Store(new StoredOptions(AggregateId, options));
        await session.SaveChangesAsync(Ct);
        var loaded = await LoadAsync<StoredOptions>(AggregateId);

        // Assert
        loaded!.Options.Formats.Should().AllBeOfType<AttributesFormat>();
        loaded.Options.Formats.OfType<AttributesFormat>().Single().Selectors.Should().Equal(asked);
    }

    [Fact]
    public async Task Given_Stored_Formats_And_Actions_They_Are_Read_Back()
    {
        // Arrange
        var options = new ScrapeOptions
        {
            Formats = [new ScreenshotFormat { FullPage = true, Quality = 80 }, new LinksFormat()],
            Browser = new()
            {
                Actions =
                [
                    new ClickAction { Selector = "#more", All = true },
                    new ScrollAction { Amount = new(ScrollUnit.Max) },
                    new ScrollAction { Amount = new(ScrollUnit.Pixels, 400) }
                ]
            }
        };

        var stored = new StoredOptions(AggregateId, options);
        await using var session = NewSession();

        // Act
        session.Store(stored);
        await session.SaveChangesAsync(Ct);
        var loaded = await LoadAsync<StoredOptions>(AggregateId);

        // Assert
        loaded!.Options.Formats.Should().Equal(options.Formats);
        loaded.Options.Browser.Actions.Should().Equal(options.Browser.Actions);
    }

    public sealed record StoredOptions(Guid Id, ScrapeOptions Options);
}

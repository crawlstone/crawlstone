using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Events;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;

namespace Crawlstone.Engine.Tests.Proxies.Storage;

public class ProxyAdministrationTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    private ProxyDetails WithLogin =>
        Proxy.Details.Default with
        {
            User = Proxy.User,
            Password = Proxy.Password
        };

    [Fact]
    public async Task A_Proxy_Is_Stored_As_Entered_With_Its_Password_Encrypted()
    {
        // Act
        var id = await AddAsync(WithLogin with { Host = $" {Proxy.Details.Default.Host.ToUpperInvariant()} " });

        // Assert
        var stored = (await StateOfAsync(id)).Proxy;
        stored.Enabled.Should().BeTrue();
        stored.User.Should().Be(Proxy.User);
        stored.Host.Should().Be(Proxy.Details.Default.Host);
        stored.PasswordProtected.Should().NotContain(Proxy.Password);
        Service<ProxySecrets>().Unprotect(stored.PasswordProtected).Should().Be(Proxy.Password);
    }

    [Theory]
    [InlineData("two words", 80, "AT", "host")]
    [InlineData("proxy.test", 0, "AT", "port")]
    [InlineData("proxy.test", 65_536, "AT", "port")]
    [InlineData("proxy.test", 80, "Austria", "country")]
    public async Task Given_A_Broken_Field_The_Refusal_Names_It(string host, int port, string country, string field)
    {
        // Arrange
        var proxy = new ProxyDetails(ProxyScheme.Http, host, port)
        {
            Country = country
        };

        var add = () => AddAsync(proxy) as Task;

        // Act
        var error = await add.Assert.FailsWithAsync(ErrorCode.InvalidRequest);

        // Assert
        error.Details.Should().ContainKey(field);
    }

    [Theory]
    [InlineData("line\nbreak")]
    [InlineData("nul\0")]
    public async Task Given_A_Password_With_A_Control_Character_It_Is_Refused_Without_Repeating_It(string password)
    {
        // Arrange
        var add = () => AddAsync(WithLogin with { Password = password }) as Task;

        // Act
        var error = await add.Assert.FailsWithAsync(ErrorCode.InvalidRequest);

        // Assert
        error.Message.Should().Be("The password can't contain control characters.");
    }

    [Fact]
    public async Task Given_Two_Instances_That_Add_The_Same_Proxy_One_Is_Refused()
    {
        // Act
        var adding = Enumerable
            .Range(0, 8)
            .Select(number => number % 2 == 0 ? Proxies : OtherProxies)
            .Select(proxies => Record.ExceptionAsync(() => proxies.AddAsync(WithLogin, Member, Ct)).AsTask());

        var refusals = await Task.WhenAll(adding);

        // Assert
        refusals.Where(refusal => refusal is null).Should().ContainSingle();
        refusals.OfType<CrawlstoneException>().Should().HaveCount(7);
    }

    [Fact]
    public async Task Given_A_Change_Without_A_Password_The_Proxy_Keeps_Its_Own()
    {
        // Arrange
        var id = await AddAsync(WithLogin);
        var before = (await StateOfAsync(id)).Proxy;

        // Act
        await ChangeAsync(id, WithLogin with { Password = null, Label = "Renamed" });

        // Assert
        var after = (await StateOfAsync(id)).Proxy;
        after.Should().Be(before with { Label = "Renamed" });
    }

    [Fact]
    public async Task Given_A_Proxy_Stored_In_A_Longer_Spelling_A_Change_Keeps_Its_Password()
    {
        // Arrange
        var details = WithLogin with
        {
            Host = "2001:db8::7"
        };

        var id = await AddAsync(details);
        await GivenTheSpellingAsync(id, "2001:db8:0:0:0:0:0:7");
        var before = (await StateOfAsync(id)).Proxy;

        // Act
        await ChangeAsync(id, details with { Password = null, Label = "Renamed" });

        // Assert
        var after = (await StateOfAsync(id)).Proxy;
        after.Label.Should().Be("Renamed");
        after.PasswordProtected.Should().Be(before.PasswordProtected);
    }

    // As one entered before addresses had one spelling
    private async Task GivenTheSpellingAsync(Guid id, string host)
    {
        var known = (await StateOfAsync(id)).Proxy;
        await using var session = NewSession();

        session.Events.Append(id, new ProxyChanged(
            known.Label, known.Scheme, host, known.Port, known.User, known.PasswordProtected, known.Country,
            known.Note));

        await session.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Given_Another_Address_The_Password_Has_To_Be_Entered_Again()
    {
        // Arrange
        var id = await AddAsync(WithLogin);
        var elsewhere = WithLogin with
        {
            Password = null,
            Host = Proxy.Details.Updated.Host
        };

        var change = () => ChangeAsync(id, elsewhere);

        // Act
        var error = await change.Assert.FailsWithAsync(ErrorCode.InvalidRequest);

        // Assert
        error.Details.Should().ContainKey("password");
    }

    [Fact]
    public async Task Given_A_Change_By_Somebody_Else_Nothing_Is_Saved_Before_It_Was_Seen()
    {
        // Arrange
        var id = await AddAsync(WithLogin);
        var seen = (await StateOfAsync(id)).Proxy;
        await ChangeAsync(id, WithLogin with { Password = Proxy.Password.Updated });
        var theirs = (await StateOfAsync(id)).Proxy;
        var mine = WithLogin with
        {
            Label = "Mine",
            Password = null
        };

        // Act
        var refused = await Proxies.ChangeAsync(seen, mine, Member, Ct);
        var afterRefusal = (await StateOfAsync(id)).Proxy;
        var saved = await OtherProxies.ChangeAsync(refused!, mine, Member, Ct);
        var afterSave = (await StateOfAsync(id)).Proxy;

        // Assert
        refused.Should().Be(theirs);
        afterRefusal.Should().Be(theirs);
        saved.Should().BeNull();
        afterSave.Should().Be(theirs with { Label = "Mine" });
    }

    [Fact]
    public async Task Given_A_Proxy_Switched_Off_Meanwhile_A_Change_Of_Its_Fields_Is_Saved()
    {
        // Arrange
        var id = await AddAsync(WithLogin);
        var seen = (await StateOfAsync(id)).Proxy;
        await Proxies.DisableAsync(id, Member, Ct);

        // Act
        var theirs = await Proxies.ChangeAsync(seen, WithLogin with { Label = "Renamed" }, Member, Ct);

        // Assert
        var after = (await StateOfAsync(id)).Proxy;
        theirs.Should().BeNull();
        after.Should().Be(seen with { Label = "Renamed", Enabled = false });
    }

    [Fact]
    public async Task Given_Nothing_New_No_Event_Is_Written()
    {
        // Arrange
        var id = await AddAsync(WithLogin);

        // Act
        await ChangeAsync(id, WithLogin);
        await Proxies.EnableAsync(id, Member, Ct);

        // Assert
        var events = await FetchStreamAsync(id);
        events.Should().ContainSingle();
    }

    // Without a test page nothing else finds out that the new password is right
    [Fact]
    public async Task Given_No_Test_Page_A_Proxy_With_A_New_Password_Rests_No_Longer()
    {
        // Arrange
        var id = await AddAsync(WithLogin);
        await ReportAsync(Pool, id, ProxyOutcome.WrongPassword);
        var resting = await PickAsync();

        // Act
        await ChangeAsync(id, WithLogin with { Password = Proxy.Password.Updated });
        var picked = await PickAsync();

        // Assert
        resting.Should().BeNull();
        picked.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Disabled_Proxy_It_Serves_Again_Once_Enabled()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);

        // Act
        await Proxies.DisableAsync(id, Member, Ct);
        var disabled = await PickAsync();
        await Proxies.EnableAsync(id, Member, Ct);
        var enabled = await PickAsync();

        // Assert
        disabled.Should().BeNull();
        enabled!.Id.Should().Be(id);
    }

    [Fact]
    public async Task Given_A_Removed_Proxy_Nothing_Of_It_Is_Left_And_It_Can_Be_Added_Again()
    {
        // Arrange
        var id = await AddAsync(WithLogin);
        await ReportAsync(Pool, id, ProxyOutcome.Blocked);
        await FailAsync(id, times: 1);

        // Act
        await Proxies.RemoveAsync(id, Member, Ct);
        await ReportAsync(Pool, id, ProxyOutcome.Unreachable);
        await AddAsync(WithLogin);

        // Assert
        var health = await LoadAsync<ProxyHealth>(id);
        var picked = await PickAsync();
        health.Should().BeNull();
        picked!.Id.Should().NotBe(id);
    }

    [Fact]
    public async Task Given_No_Such_Proxy_A_Change_Of_It_Is_Not_Found()
    {
        // Arrange
        var enable = () => Proxies.EnableAsync(AggregateId, Member, Ct);

        // Act & Assert
        await enable.Assert.FailsWithAsync(ErrorCode.NotFound);
    }
}

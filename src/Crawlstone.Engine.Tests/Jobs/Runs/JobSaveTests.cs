using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Tests.Jobs.Support;
using Npgsql;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class JobSaveTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Save_The_Database_Refuses_Once_The_Page_Keeps_Its_Result()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Url("/a")));
        await held.Arrived.WaitAsync(Ct);
        await GivenARefusedSaveAsync(id);

        // Act
        held.Open();
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);
        var result = await Reader.ReadResultAsync(pages[0], Ct);

        // Assert
        pages[0].State.Should().Be(JobPageState.Completed);
        result.Should().NotBeNull();
    }

    // A sequence outlives the rollback, so only the first try is refused
    private async Task GivenARefusedSaveAsync(Guid id)
    {
        var name = $"refuse_{id:N}";
        await using var command = Service<NpgsqlDataSource>().CreateCommand(
            $"""
            create sequence {name};
            create procedure {name}() language plpgsql as $$ begin
                if nextval('{name}') = 1 then
                    raise exception 'deadlock detected' using errcode = '40P01';
                end if;
            end $$;
            """);

        await command.ExecuteNonQueryAsync(Ct);
        Fixture.Saves.Refuse(id, name);
    }
}

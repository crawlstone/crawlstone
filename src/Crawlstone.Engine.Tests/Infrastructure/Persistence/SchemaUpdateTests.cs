using Crawlstone.Engine.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Persistence;

[Collection(nameof(AppTestCollection))]
public class SchemaUpdateTests(AppFixture fixture) : TestBase(fixture)
{
    private const string Index = "mt_doc_requestrecord_idx_host_start";

    private string ConnectionString => Host.Services
        .GetRequiredService<IConfiguration>()
        .GetConnectionString(PersistenceRegistration.ConnectionStringName)!;

    [Fact]
    public async Task Given_An_Index_That_Takes_Longer_Than_A_Command_May_The_Start_Waits_For_It()
    {
        // Arrange
        await ExecuteAsync($"drop index {Index}");
        await using var writer = new NpgsqlConnection(ConnectionString);
        await writer.OpenAsync(Ct);
        await using var writing = await writer.BeginTransactionAsync(Ct);
        await using var hold = new NpgsqlCommand("lock table mt_doc_requestrecord in row exclusive mode", writer);
        await hold.ExecuteNonQueryAsync(Ct);

        // Act
        var update = UpdateWithin(seconds: 1).StartAsync(Ct);
        await Task
            .WhenAny(update, WaitForIndexingAsync(seconds: 3))
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        await writing.CommitAsync(Ct);
        await update;

        // Assert
        (await ScalarAsync($"select count(*) from pg_indexes where indexname = '{Index}'")).Should().Be(1);
    }

    [Fact]
    public async Task Given_Two_Instances_That_Start_At_Once_Both_Come_Through()
    {
        // Arrange
        await ExecuteAsync($"drop index {Index}");

        // Act
        await Task.WhenAll(UpdateWithin(seconds: 30).StartAsync(Ct), UpdateWithin(seconds: 30).StartAsync(Ct));

        // Assert
        (await ScalarAsync($"select count(*) from pg_indexes where indexname = '{Index}'")).Should().Be(1);
    }

    [Fact]
    public void Given_The_Host_The_Update_Comes_Before_Marten_Looks_At_The_Schema()
    {
        // Act
        var services = Host.Services
            .GetServices<IHostedService>()
            .Select(service => service.GetType().Name)
            .ToList();

        // Assert
        services.Should().Contain("MartenActivator");
        services.IndexOf(nameof(SchemaUpdate)).Should().BeInRange(0, services.IndexOf("MartenActivator") - 1);
    }

    // With the time limit an operator may have set for commands
    private SchemaUpdate UpdateWithin(int seconds)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new($"ConnectionStrings:{PersistenceRegistration.ConnectionStringName}",
                $"{ConnectionString};Command Timeout={seconds}")])
            .Build();

        return ActivatorUtilities.CreateInstance<SchemaUpdate>(Host.Services, (IConfiguration)configuration);
    }

    // Until Postgres says that the index has waited that long
    private async Task WaitForIndexingAsync(int seconds)
    {
        const string waiting = "select count(*) from pg_stat_activity where datname = current_database() "
            + "and wait_event_type = 'Lock' and query ilike '%create index%'";
        while (await ScalarAsync($"{waiting} and now() - query_start > interval '{seconds} seconds'") == 0)
        {
            await ExecuteAsync("select pg_sleep(0.1)");
        }
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var command = Host.Services.GetRequiredService<NpgsqlDataSource>().CreateCommand(sql);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task<long> ScalarAsync(string sql)
    {
        await using var command = Host.Services.GetRequiredService<NpgsqlDataSource>().CreateCommand(sql);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }
}

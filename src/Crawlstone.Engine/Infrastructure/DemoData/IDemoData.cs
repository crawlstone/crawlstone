namespace Crawlstone.Engine.Infrastructure.DemoData;

/// <summary>
/// The demo data of one feature, added by its registration with `AddDemoData`. It runs in Development only, may run
/// again on the same database and then adds nothing twice.
/// </summary>
public interface IDemoData
{
    Task SeedAsync(CancellationToken cancellationToken);
}

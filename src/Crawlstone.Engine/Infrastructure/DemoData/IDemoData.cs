namespace Crawlstone.Engine.Infrastructure.DemoData;

/// <summary>
/// The demo data of one feature, added by its registration with <c>AddDemoData</c>.
/// It runs in Development only.
/// </summary>
public interface IDemoData
{
    /// <summary>
    /// Writes the demo data.
    /// It may run again on the same database and then adds nothing twice.
    /// </summary>
    Task SeedAsync(CancellationToken cancellationToken);
}

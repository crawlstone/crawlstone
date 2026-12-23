using Crawlstone.Features;
using Crawlstone.Infrastructure.Hosting;

return await CrawlstoneStart.RunAsync(args, static args =>
{
    var builder = WebApplication.CreateBuilder(args);
    builder.AddCrawlstoneInfrastructure();
    builder.Services.AddFeatures();

    var app = builder.Build();
    app.MapCrawlstoneInfrastructure();
    app.MapFeatures();
    return app;
});

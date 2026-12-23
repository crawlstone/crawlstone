using Crawlstone.Features;
using Crawlstone.Infrastructure.Hosting;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddCrawlstoneInfrastructure();
builder.Services.AddFeatures();

var app = builder.Build();
app.MapCrawlstoneInfrastructure();
app.MapFeatures();

return await app.RunJasperFxCommands(args);

using Crawlstone.Engine;
using Crawlstone.Features.Playground;
using Crawlstone.Infrastructure.Rendering;
using Crawlstone.Security;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddCrawlstoneEngine();
builder.AddSecurity();
builder.Services.AddCrawlstoneRendering();
builder.Services.AddPlayground();

var app = builder.Build();
app.MapCrawlstoneEngine();
app.MapSecurity();
app.MapCrawlstoneRendering();

return await app.RunJasperFxCommands(args);

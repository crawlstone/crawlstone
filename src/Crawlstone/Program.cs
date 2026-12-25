using Crawlstone.Engine;
using Crawlstone.Features.Playground;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Rendering;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddCrawlstoneEngine();
builder.AddCrawlstoneAuthentication();
builder.Services.AddSignInPolicies();
builder.Services.AddCrawlstoneRendering();
builder.Services.AddPlayground();

var app = builder.Build();
app.MapCrawlstoneEngine();
app.MapCrawlstoneAuthentication();
app.MapCrawlstoneRendering();

return await app.RunJasperFxCommands(args);

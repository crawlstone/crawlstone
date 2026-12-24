using Crawlstone;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddCrawlstoneEngine();
builder.AddDashboard();

var app = builder.Build();
app.MapCrawlstoneEngine();
app.MapDashboard();

return await app.RunJasperFxCommands(args);

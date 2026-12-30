using Crawlstone.Accounts;
using Crawlstone.Common.Dashboard;
using Crawlstone.Engine;
using Crawlstone.Dashboard.Playground;
using Crawlstone.Security;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddCrawlstoneEngine();
builder.AddSecurity();
builder.Services.AddAccounts();
builder.Services.AddDashboard();
builder.Services.AddPlayground();

var app = builder.Build();
app.MapCrawlstoneEngine();
app.MapSecurity();
app.MapAccounts();
app.MapDashboard();
return await app.RunJasperFxCommands(args);

using Flint.Features;
using Flint.Infrastructure.Hosting;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddFlintInfrastructure();
builder.Services.AddFeatures();

var app = builder.Build();
app.MapFlintInfrastructure();
app.MapFeatures();

return await app.RunJasperFxCommands(args);

using Flint.Features.Status;
using Flint.Infrastructure.Hosting;
using JasperFx;

var builder = WebApplication.CreateBuilder(args);
builder.AddFlintInfrastructure();
builder.Services.AddStatus();

var app = builder.Build();
app.MapFlintInfrastructure();

return await app.RunJasperFxCommands(args);

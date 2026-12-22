using Flint.Features;
using Flint.Infrastructure.Hosting;

return await FlintStart.RunAsync(args, static args =>
{
    var builder = WebApplication.CreateBuilder(args);
    builder.AddFlintInfrastructure();
    builder.Services.AddFeatures();

    var app = builder.Build();
    app.MapFlintInfrastructure();
    app.MapFeatures();
    return app;
});

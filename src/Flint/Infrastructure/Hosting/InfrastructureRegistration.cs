using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Flint.Infrastructure.Blobs;
using Flint.Infrastructure.DataProtection;
using Flint.Infrastructure.Health;
using Flint.Infrastructure.Http;
using Flint.Infrastructure.Live;
using Flint.Infrastructure.Messaging;
using Flint.Infrastructure.Persistence;
using Flint.Infrastructure.Rendering;
using Flint.Infrastructure.Retention;
using Flint.Infrastructure.Telemetry;

namespace Flint.Infrastructure.Hosting;

public static class InfrastructureRegistration
{
    extension(WebApplicationBuilder builder)
    {
        // Everything but the features, which Program.cs adds one line each
        public WebApplicationBuilder AddFlintInfrastructure()
        {
            var shutdown = ShutdownOptionsOf(builder.Configuration);
            builder.Services.AddFlintShutdown(shutdown);

            builder.Services.AddFlintPersistence(builder.Configuration);
            builder.AddFlintMessaging(shutdown.GracePeriod + ShutdownOptions.Unwinding);
            builder.AddFlintTelemetry();
            builder.Services.AddFlintHealth();
            builder.Services.AddFlintHttp(builder.Configuration);
            builder.Services.AddFlintDataProtection(builder.Configuration);
            builder.AddFlintAuthentication();
            builder.Services.AddFlintAuthorization();
            builder.Services.AddFlintRendering();
            builder.Services.AddFlintBlobs();
            builder.Services.AddFlintRetention();
            builder.Services.AddFlintLiveFeed();

            return builder;
        }
    }

    // The section's settings, the defaults where it has none
    private static ShutdownOptions ShutdownOptionsOf(IConfiguration configuration) =>
        configuration
            .GetSection(ShutdownOptions.Section)
            .Get<ShutdownOptions>() ?? new ShutdownOptions();

    extension(WebApplication app)
    {
        public WebApplication MapFlintInfrastructure()
        {
            app.UseFlintHttp();

            // Behind the error handling and the authorization, ahead of every endpoint
            app.UseMiddleware<RequestDrain>();

            app.MapFlintHealth();
            app.MapFlintAuthentication();
            app.MapFlintRendering();

            return app;
        }
    }
}

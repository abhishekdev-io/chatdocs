using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace ChatDocs.Api.Common.HealthCheck;

public static class HealthCheckExtensions
{
    public static WebApplication MapHealthCheckEndpoints(
        this WebApplication app)
    {
        // Overall health
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        // Liveness
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        // Readiness
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        return app;
    }
}
using Hangfire;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ChatDocs.Api.Common.HealthCheck;

public sealed class HangfireHealthCheck(
    JobStorage storage) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var servers = storage
                .GetMonitoringApi()
                .Servers();

            if (servers.Count == 0)
            {
                return Task.FromResult(
                    HealthCheckResult.Unhealthy(
                        "No Hangfire servers are available."));
            }

            var activeServer = servers.Any(server =>
                DateTime.UtcNow - server.Heartbeat <= TimeSpan.FromMinutes(1));

            return Task.FromResult(
                activeServer
                    ? HealthCheckResult.Healthy(
                        $"{servers.Count} Hangfire server(s) available.")
                    : HealthCheckResult.Unhealthy(
                        "No active Hangfire server heartbeat detected."));
        }
        catch (Exception)
        {
            return Task.FromResult(
                HealthCheckResult.Unhealthy(
                    "Unable to access Hangfire storage."));
        }
    }
}
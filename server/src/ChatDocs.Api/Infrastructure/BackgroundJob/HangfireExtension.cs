using ChatDocs.Api.Features.Ingestion;
using ChatDocs.Api.Features.Ingestion.config;
using Hangfire;
using Hangfire.PostgreSql;

namespace ChatDocs.Api.Infrastructure.BackgroundJob;

public static class HangfireExtension
{
    public static IServiceCollection SetupHangfire(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("HangfireConnection")
                ?? throw new InvalidOperationException("HangfireConnection is missing.");

        services.Configure<IngestionOption>(
            configuration.GetSection(
                IngestionOption.SectionName));

        services.AddHangfire((provider,config) =>
        {
            config
                .SetDataCompatibilityLevel(
                    CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(options =>
                {
                    options.UseNpgsqlConnection(connectionString);
                });
            
            config.UseFilter(
                provider.GetRequiredService<IngestionFailedStateFilter>());
        });

        var ingestionWorkerCount = configuration
            .GetValue("Ingestion:WorkerCount", 1);
        
        var deletionWorkerCount = configuration
            .GetValue("Deletion:WorkerCount", 1);


        services.AddHangfireServer(options =>
        {
            options.ServerName = "ingestion-server";
            options.WorkerCount = ingestionWorkerCount;
            options.Queues = ["ingestion"];
        });


        services.AddHangfireServer(options =>
        {
            options.ServerName = "deletion-server";
            options.WorkerCount = deletionWorkerCount;
            options.Queues = ["deletion"];
        });

        return services;
    }
}

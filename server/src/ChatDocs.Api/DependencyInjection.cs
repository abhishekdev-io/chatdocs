using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Common.HealthCheck;
using ChatDocs.Api.Features.Auth;
using ChatDocs.Api.Features.Auth.Register;
using ChatDocs.Api.Features.Chat.Services;
using ChatDocs.Api.Features.Documents.Delete;
using ChatDocs.Api.Features.Ingestion;
using ChatDocs.Api.Infrastructure.AI;
using ChatDocs.Api.Infrastructure.AI.LLMServices;
using ChatDocs.Api.Infrastructure.Authentication;
using ChatDocs.Api.Infrastructure.BackgroundJob;
using ChatDocs.Api.Infrastructure.BackgroundJob.Jobs;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Infrastructure.Realtime;
using ChatDocs.Api.Infrastructure.FileStorage;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api;

public static class DependencyInjection
{
    public static void AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        //Database
        services.AddDbContext<AppDbContext>(o =>
            o.UseNpgsql(configuration.GetConnectionString("Db"), n => n.UseVector()));
        
        //healthcheck
        services.AddHealthChecks()
            .AddCheck<PostgreSqlHealthCheck>(
                name: "postgresql",
                tags: ["ready"])
            .AddCheck<HangfireHealthCheck>(
                name: "hangfire",
                tags: ["ready"]);
        
        //Authentication
        services.AddAuthService(configuration);

        //External services
        AIExtensions.RegisterExternalServices(services, configuration);

        //Hangfire configuration
        HangfireExtension.SetupHangfire(services, configuration);
        
        //Services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IQuestionAnsweringService,QuestionAnsweringService>();
        services.AddScoped<ILlmService, GeminiClient>();
        
        //Ingestion
        services.AddScoped<PdfExtractionService>()
                .AddScoped<TextChunker>()
                .AddScoped<IngestionService>();
                
        
        //Delete Document
        services.AddScoped<DocumentDeletionService>();
        
        //Retrival
        services.AddScoped<ChunkRetriever>();
        

        //Context
        services.AddScoped<ICurrentUser, CurrentUserService>();
        services.AddHttpContextAccessor();

        //FluentValidation
        services.AddValidatorsFromAssemblyContaining<RegisterValidator>();

        //backgroundjobs
        services.AddScoped<IngestBackgroundJob>();
        services.AddSingleton<IngestionFailedStateFilter>();
        services.AddScoped<IngestionFailedStateFilterHandler>();
        services.AddScoped<DeletionBackgroundJob>();

        //Realtime
        services.AddSignalR();
        services.AddScoped<DocumentStatusNotifier>();

    }
}

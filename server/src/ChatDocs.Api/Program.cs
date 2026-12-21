using ChatDocs.Api;
using ChatDocs.Api.Common.ExceptionHandler;
using ChatDocs.Api.Features.Auth.Register;
using ChatDocs.Api.Features.Auth.Login;
using ChatDocs.Api.Features.Documents.Upload;
using ChatDocs.Api.Features.Teams.Create;
using ChatDocs.Api.Infrastructure.Authentication;
using ChatDocs.Api.Features.Teams.AddDocument;
using ChatDocs.Api.Features.Teams.AddTeamUser;
using ChatDocs.Api.Features.Documents.GetMyDocs;
using ChatDocs.Api.Features.Documents.DownloadDocs;
using Microsoft.OpenApi;
using ChatDocs.Api.Features.Chat.AskQuestion;
using ChatDocs.Api.Features.Teams.GetAllTeams;
using Hangfire;
using ChatDocs.Api.Infrastructure.BackgroundJob;
using ChatDocs.Api.Features.Documents.Delete;
using ChatDocs.Api.Features.Teams.RemoveDocument;
using ChatDocs.Api.Features.Teams.Delete;
using ChatDocs.Api.Infrastructure.Realtime;
using ChatDocs.Api.Features.Documents.DocStatus;
using ChatDocs.Api.Features.Teams.RemoveUser;
using ChatDocs.Api.Features.Teams.GetTeamUsers;
using ChatDocs.Api.Features.Auth.GetAllUsers;
using ChatDocs.Api.Features.Teams.GetTeamDocuments;
using ChatDocs.Api.Features.Chat.Conversations.Create;
using ChatDocs.Api.Features.Chat.Conversations.GetAllConversation;
using ChatDocs.Api.Features.Chat.Conversations.GetAllMessagesByConversation;
using ChatDocs.Api.Features.Chat.Conversations.SendMessage;
using ChatDocs.Api.Features.Chat.Conversations.Delete;
using Serilog;
using Asp.Versioning;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;
using ChatDocs.Api.Common.OpenApi;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using ChatDocs.Api.Common.HealthCheck;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    //serilog
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName());

    builder.Services.AddDependencies(builder.Configuration);

    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    builder.Services.AddEndpointsApiExplorer();

    //swagger
    builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT access token."
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });

    //api versioning
    builder.Services
        .AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = false;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        })
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

    builder.Services.AddAntiforgery();

    var app = builder.Build();

    //api versions
    var api = app.NewVersionedApi();
    var v1 = api
        .MapGroup("/api/v{version:apiVersion}")
        .HasApiVersion(1.0);

    //logging
    app.Use(async (ctx, next) =>
    {
        var id = ctx.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        ctx.Response.Headers["X-Correlation-ID"] = id;
        using (Serilog.Context.LogContext.PushProperty("CorrelationId", id))
            await next();
    });

    app.UseSerilogRequestLogging();

    app.UseExceptionHandler();

    app.UseAuthentication();
    app.UseAuthorization();
    
    //health check
    app.MapHealthCheckEndpoints();

    //realtime
    app.MapHub<DocumentStatusHub>("/hubs/documents");

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            var descriptions = app.DescribeApiVersions();

            foreach (var description in descriptions)
            {
                options.SwaggerEndpoint(
                    $"/swagger/{description.GroupName}/swagger.json",
                    description.GroupName.ToUpperInvariant());
            }
        });
    }

    //seed admin user
    using (var scope = app.Services.CreateScope())
    {
        await IdentitySeeder.SeedAsync(scope.ServiceProvider);
    }

    //hangfire-dashboard
    var dashboard = app.Configuration.GetSection("SeedAdmin");
    app.MapHangfireDashboard("/hangfire", new DashboardOptions
    {
        Authorization =
        [
            new HangfireAuthFilter(
                dashboard["Email"] ?? throw new InvalidOperationException("Dashboard email missing"),
                dashboard["Password"] ?? throw new InvalidOperationException("Dashboard password missing"))
        ]
    })
    .AllowAnonymous();


    // Endpoints

    //Auth
    Login.MapEndpoint(v1);
    Register.MapEndpoint(v1);
    RegisterAdmin.MapEndpoint(v1);
    GetAllUsers.MapEndpoint(v1);
    //Document
    UploadDocument.MapEndpoint(v1);
    DownloadDocument.MapEndpoint(v1);
    GetMyDocs.MapEndpoint(v1);
    DeleteDocument.MapEndpoint(v1);
    GetDocumentStatus.MapEndpoint(v1);
    //Teams
    GetAllTeams.MapEndpoint(v1);
    CreateTeam.MapEndpoint(v1);
    DeleteTeam.MapEndpoint(v1);
    GetTeamDocuments.MapEndpoint(v1);
    AddDocument.MapEndpoint(v1);
    RemoveDocument.MapEndpoint(v1);
    GetTeamUsers.MapEndpoint(v1);
    AddTeamUser.MapEndpoint(v1);
    RemoveTeamUser.MapEndpoint(v1);
    //Chat
    AskQuestion.MapEndpoint(v1);
    SendMessage.MapEndpoint(v1);
    CreateConversation.MapEndpoint(v1);
    GetAllConversation.MapEndpoint(v1);
    GetAllMessages.MapEndpoint(v1);
    DeleteConversation.MapEndpoint(v1);

    app.Run();

}
catch (Exception ex)
{
    Log.Fatal(ex, "ChatDocs terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}


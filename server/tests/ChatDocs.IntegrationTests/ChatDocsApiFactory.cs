using System.Net.Http.Headers;
using System.Net.Http.Json;
using ChatDocs.Api.Features.Auth.Login;
using ChatDocs.Api.Features.Auth.Register;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace ChatDocs.IntegrationTests;

public sealed class ChatDocsApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SeedAdminEmail = "admin@test.local";
    public const string SeedAdminPassword = "AdminTest@123";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg17")
        .WithDatabase("chatdocs_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, n => n.UseVector())
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Db"] = ConnectionString,
            ["ConnectionStrings:HangfireConnection"] = ConnectionString,
            ["SeedAdmin:Email"] = SeedAdminEmail,
            ["SeedAdmin:Password"] = SeedAdminPassword,
            ["Jwt:Issuer"] = "ChatDocs.Api.Test",
            ["Jwt:Audience"] = "ChatDocs.Client.Test",
            ["Jwt:Key"] = "integration-test-jwt-signing-key-minimum-32-chars!",
            ["Jwt:ExpiryMinutes"] = "60",
            ["Gemini:ApiKey"] = "test-gemini-key",
            ["Gemini:ChatModel"] = "gemini-test",
            ["Gemini:EmbeddingModel"] = "gemini-embedding-test",
            ["Cohere:ApiKey"] = "test-cohere-key",
            ["Cohere:BaseUrl"] = "https://api.cohere.com/",
            ["Cohere:Model"] = "rerank-test"
        };

        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(settings);
        });
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(email, password));
        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    public async Task<(string Email, string Password, RegisterResponse User)> RegisterEmployeeAsync(
        HttpClient client,
        string? prefix = null)
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var username = $"{prefix ?? "emp"}_{id}";
        var email = $"{username}@test.local";
        const string password = "Password@123";

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterCommand(username, email, password));

        response.EnsureSuccessStatusCode();

        var user = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(user);

        return (email, password, user);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

using System.Net;
using System.Net.Http.Json;
using ChatDocs.Api.Features.Auth.Login;
using ChatDocs.Api.Features.Auth.Register;

namespace ChatDocs.IntegrationTests;

[Collection(ApiIntegrationCollection.Name)]
[Trait("Category", "Integration")]
public class AuthAndVersioningTests(ChatDocsApiFactory factory)
{
    [Fact]
    public async Task RegisterAndLogin_Succeeds_AndReturnsJwtWithRole()
    {
        var client = factory.CreateClient();
        var (email, password, registered) = await factory.RegisterEmployeeAsync(client, "auth");

        Assert.NotEqual(Guid.Empty, registered.UserId);
        Assert.Equal(email, registered.Email);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(email, password));

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.Contains("Employee", login.Roles);
    }

    [Fact]
    public async Task Register_WithInvalidPayload_Returns400ValidationProblem()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterCommand("ab", "not-an-email", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401Unauthorized()
    {
        var client = factory.CreateClient();
        var (email, _, _) = await factory.RegisterEmployeeAsync(client, "badpwd");

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(email, "WrongPassword@999"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401Unauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/teams");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UnversionedApiRoute_Returns404NotFound()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/teams");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task VersionedEndpoint_ReportsSupportedApiVersionAndEchoesCorrelationId()
    {
        var client = await factory.CreateAuthenticatedClientAsync(
            ChatDocsApiFactory.SeedAdminEmail,
            ChatDocsApiFactory.SeedAdminPassword);
        var correlationId = $"ci-{Guid.NewGuid():N}";

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/teams");
        request.Headers.Add("X-Correlation-ID", correlationId);

        var response = await client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues("X-Correlation-ID", out var correlationValues));
        Assert.Equal(correlationId, correlationValues.Single());

        Assert.True(response.Headers.TryGetValues("api-supported-versions", out var versions));
        Assert.Contains(versions, v => v.Contains("1.0"));
    }
}

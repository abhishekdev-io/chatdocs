using System.Net;
using System.Net.Http.Json;
using ChatDocs.Api.Common.Pagination;
using ChatDocs.Api.Features.Chat.Conversations.Create;
using ChatDocs.Api.Features.Chat.Conversations.GetAllConversation;
using ChatDocs.Api.Features.Teams.Create;
using ChatDocs.Api.Features.Teams.GetAllTeams;

namespace ChatDocs.IntegrationTests.Automation;

[Collection(ApiIntegrationCollection.Name)]
[Trait("Category", "Automation")]
public class ApiSmokeFlowTests(ChatDocsApiFactory factory)
{
    [Fact]
    public async Task AdminCanCreateAndListTeam_AndDuplicateReturnsConflict()
    {
        var adminClient = await factory.CreateAuthenticatedClientAsync(
            ChatDocsApiFactory.SeedAdminEmail,
            ChatDocsApiFactory.SeedAdminPassword);

        var teamName = $"CI-Team-{Guid.NewGuid():N}"[..20];
        var command = new CreateTeamCommand(teamName, "Automated CI smoke test team");

        var createResponse = await adminClient.PostAsJsonAsync("/api/v1/teams", command);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var duplicateResponse = await adminClient.PostAsJsonAsync("/api/v1/teams", command);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        var listResponse = await adminClient.GetAsync("/api/v1/teams");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var teams = await listResponse.Content.ReadFromJsonAsync<List<TeamsResponse>>();
        Assert.NotNull(teams);
        Assert.Contains(teams, t => t.Name == teamName);
    }

    [Fact]
    public async Task EmployeeCannotCreateTeam_Returns403Forbidden()
    {
        var anonClient = factory.CreateClient();
        var (email, password, _) = await factory.RegisterEmployeeAsync(anonClient, "rbac");
        var employeeClient = await factory.CreateAuthenticatedClientAsync(email, password);

        var response = await employeeClient.PostAsJsonAsync(
            "/api/v1/teams",
            new CreateTeamCommand($"Denied-{Guid.NewGuid():N}"[..20], "Should be forbidden"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ConversationLifecycle_CreateListDelete_Succeeds()
    {
        var anonClient = factory.CreateClient();
        var (email, password, _) = await factory.RegisterEmployeeAsync(anonClient, "chat");
        var employeeClient = await factory.CreateAuthenticatedClientAsync(email, password);

        // Create
        var createResponse = await employeeClient.PostAsync("/api/v1/chat/conversations", null);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CreateConversationResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/v1/chat/conversations/{created.Id}", createResponse.Headers.Location?.ToString());

        // List
        var listResponse = await employeeClient.GetAsync("/api/v1/chat/conversations?pageNumber=1&pageSize=20");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<ConversationResponse>>();
        Assert.NotNull(page);
        Assert.Contains(page.Items, c => c.Id == created.Id);

        // Delete
        var deleteResponse = await employeeClient.DeleteAsync($"/api/v1/chat/conversations/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
    }
}

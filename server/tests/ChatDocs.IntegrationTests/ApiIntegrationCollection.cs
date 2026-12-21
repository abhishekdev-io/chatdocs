namespace ChatDocs.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiIntegrationCollection : ICollectionFixture<ChatDocsApiFactory>
{
    public const string Name = "ApiIntegration";
}

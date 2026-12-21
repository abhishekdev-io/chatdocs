using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.AddDocument;

public static class AddDocument
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/teams/{teamId:guid}/documents", Handle)
            .RequireAuthorization(policy => policy.RequireRole("Admin"))
            .WithTags("Teams")
            .AddEndpointFilter<ValidationFilter<AddDocumentCommand>>();
    }
 
     private static async Task<IResult> Handle(
        Guid teamId,
        AddDocumentCommand request,
        AppDbContext context,
        CancellationToken ct)
    {
        var teamExists = await context.Teams
            .AnyAsync(x => x.Id == teamId, ct);

        if (!teamExists)
            return Results.NotFound("Team not found.");

        var documentExists = await context.Documents
            .AnyAsync(x => x.Id == request.DocumentId, ct);

        if (!documentExists)
            return Results.NotFound("Document not found.");

        var alreadyAssigned = await context.TeamDocuments
            .AnyAsync(x =>
                x.TeamId == teamId &&
                x.DocumentId == request.DocumentId, ct);

        if (alreadyAssigned)
            return Results.Conflict("Document is already assigned to this team.");

        var teamDocument = new TeamDocument
        {
            TeamId = teamId,
            DocumentId = request.DocumentId
        };

        context.TeamDocuments.Add(teamDocument);

        await context.SaveChangesAsync(ct);

        return Results.NoContent();
    }
}

using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Features.Chat.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace ChatDocs.Api.Features.Chat.AskQuestion;

public record AskQuestionCommand( string Question);

public static class AskQuestion
{
    public static void MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/chat/ask", Handle)
        .RequireAuthorization()
        .WithName("AskQuestion")
        .WithTags("Chat")
        .Produces<AskQuestionResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .AddEndpointFilter<ValidationFilter<AskQuestionCommand>>();
    }
    

    private static async Task<Ok<AskQuestionResponse>> Handle(
        [FromBody]AskQuestionCommand request,
        [FromServices]IQuestionAnsweringService questionAnsweringService,
        CancellationToken cancellationToken)
    {
        var response = await questionAnsweringService.AnswerAsync(
            request.Question,
            null,
            cancellationToken);
        
        return TypedResults.Ok(response);

    }

}
  
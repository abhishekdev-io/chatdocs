using FluentValidation;

namespace ChatDocs.Api.Features.Teams.AddDocument;

public class AddDocumentValidator : AbstractValidator<AddDocumentCommand>
{
    public AddDocumentValidator()
    {
        RuleFor(x => x.DocumentId)
            .NotEmpty()
            .WithMessage("Document ID is required."); 
    }
}

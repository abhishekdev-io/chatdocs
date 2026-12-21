using FluentValidation;

namespace ChatDocs.Api.Features.Chat.AskQuestion;

public class AskQuestionValidator : AbstractValidator<AskQuestionCommand>
{
    public AskQuestionValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty()
            .WithMessage("Question cannot be empty.")
            .MaximumLength(2000)
            .WithMessage("Question cannot exceed 2000 characters.");
    }
}

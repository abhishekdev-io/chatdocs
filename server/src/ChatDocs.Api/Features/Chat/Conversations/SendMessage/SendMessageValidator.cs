using FluentValidation;

namespace ChatDocs.Api.Features.Chat.Conversations.SendMessage;

public class SendMessageValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty()
            .WithMessage("Message cannot be empty.")
            .MaximumLength(2000)
            .WithMessage("Message cannot exceed 2000 characters.");
    }
}

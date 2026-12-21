using FluentValidation;

namespace ChatDocs.Api.Features.Teams.AddTeamUser;

public class AddTeamUserValidator : AbstractValidator<AddTeamUserCommand>
{
    public AddTeamUserValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");
    }
}

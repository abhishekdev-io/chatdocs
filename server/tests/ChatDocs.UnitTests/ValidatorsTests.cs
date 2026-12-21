using ChatDocs.Api.Features.Auth.Login;
using ChatDocs.Api.Features.Auth.Register;
using ChatDocs.Api.Features.Chat.AskQuestion;
using ChatDocs.Api.Features.Chat.Conversations.SendMessage;
using ChatDocs.Api.Features.Teams.Create;

namespace ChatDocs.UnitTests;

public class ValidatorsTests
{
    [Fact]
    public void LoginValidator_AcceptsValidCommand()
    {
        var validator = new LoginValidator();
        var result = validator.Validate(new LoginCommand("user@example.com", "Password123!"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Password123!", "Email")]
    [InlineData("not-an-email", "Password123!", "Email")]
    [InlineData("user@example.com", "", "Password")]
    [InlineData("user@example.com", "short", "Password")]
    public void LoginValidator_RejectsInvalidCommand(string email, string password, string expectedProperty)
    {
        var validator = new LoginValidator();
        var result = validator.Validate(new LoginCommand(email, password));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedProperty);
    }

    [Fact]
    public void RegisterValidator_AcceptsValidCommand()
    {
        var validator = new RegisterValidator();
        var result = validator.Validate(new RegisterCommand("alice", "alice@example.com", "Password123!"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "alice@example.com", "Password123!", "Username")]
    [InlineData("ab", "alice@example.com", "Password123!", "Username")]
    [InlineData("alice", "bad-email", "Password123!", "Email")]
    [InlineData("alice", "alice@example.com", "1234567", "Password")]
    public void RegisterValidator_RejectsInvalidCommand(
        string username,
        string email,
        string password,
        string expectedProperty)
    {
        var validator = new RegisterValidator();
        var result = validator.Validate(new RegisterCommand(username, email, password));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedProperty);
    }

    [Fact]
    public void CreateTeamValidator_AcceptsValidCommand()
    {
        var validator = new CreateTeamValidator();
        var result = validator.Validate(new CreateTeamCommand("Engineering", "Core engineering team"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateTeamValidator_RejectsEmptyNameAndTooLongDescription()
    {
        var validator = new CreateTeamValidator();
        var result = validator.Validate(new CreateTeamCommand("", new string('d', 501)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTeamCommand.Name));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTeamCommand.Description));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("What is the refund policy?", true)]
    public void AskQuestionValidator_ValidatesQuestion(string question, bool expectedValid)
    {
        var validator = new AskQuestionValidator();
        var result = validator.Validate(new AskQuestionCommand(question));

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void SendMessageValidator_RejectsMessageOver2000Chars()
    {
        var validator = new SendMessageValidator();
        var result = validator.Validate(new SendMessageCommand(new string('m', 2001)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SendMessageCommand.Message));
    }
}

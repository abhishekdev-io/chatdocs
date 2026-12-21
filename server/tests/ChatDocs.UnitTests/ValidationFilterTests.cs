using ChatDocs.Api.Common.Validation;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;

namespace ChatDocs.UnitTests;

public class ValidationFilterTests
{
    public record SampleRequest(string Name);

    [Fact]
    public async Task InvokeAsync_CallsNext_WhenRequestIsValid()
    {
        var validator = Substitute.For<IValidator<SampleRequest>>();
        validator
            .ValidateAsync(Arg.Any<SampleRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult());

        var filter = new ValidationFilter<SampleRequest>(validator);
        var context = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), new SampleRequest("ok"));
        var expected = Results.Ok("passed");
        var nextCalled = false;

        var result = await filter.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>(expected);
        });

        Assert.True(nextCalled);
        Assert.Same(expected, result);
    }

    [Fact]
    public async Task InvokeAsync_ReturnsValidationProblem_WhenRequestIsInvalid()
    {
        var validator = Substitute.For<IValidator<SampleRequest>>();
        validator
            .ValidateAsync(Arg.Any<SampleRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult(
            [
                new ValidationFailure(nameof(SampleRequest.Name), "Name is required.")
            ]));

        var filter = new ValidationFilter<SampleRequest>(validator);
        var context = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), new SampleRequest(""));
        var nextCalled = false;

        var result = await filter.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>(Results.Ok());
        });

        Assert.False(nextCalled);
        var problem = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CallsNext_WhenRequestArgumentIsMissing()
    {
        var validator = Substitute.For<IValidator<SampleRequest>>();
        var filter = new ValidationFilter<SampleRequest>(validator);
        var context = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), "unrelated-arg");
        var nextCalled = false;

        await filter.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>(Results.Ok());
        });

        Assert.True(nextCalled);
        await validator.DidNotReceive().ValidateAsync(Arg.Any<SampleRequest>(), Arg.Any<CancellationToken>());
    }
}

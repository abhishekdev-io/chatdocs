using System.Text.Json;
using ChatDocs.Api.Common.ExceptionHandler;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using NSubstitute;

namespace ChatDocs.UnitTests;

public class GlobalExceptionHandlerTests
{
    private readonly IProblemDetailsService _problemDetailsService = Substitute.For<IProblemDetailsService>();
    private readonly ILogger<GlobalExceptionHandler> _logger = Substitute.For<ILogger<GlobalExceptionHandler>>();
    private readonly IHostEnvironment _environment = Substitute.For<IHostEnvironment>();

    private ProblemDetailsContext? _capturedContext;

    public GlobalExceptionHandlerTests()
    {
        _problemDetailsService
            .TryWriteAsync(Arg.Any<ProblemDetailsContext>())
            .Returns(callInfo =>
            {
                _capturedContext = callInfo.Arg<ProblemDetailsContext>();
                return ValueTask.FromResult(true);
            });
    }

    private static DefaultHttpContext CreateHttpContext(string method = "GET", string path = "/api/v1/test")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        return context;
    }

    [Fact]
    public async Task TryHandleAsync_MapsBadHttpRequestException_ToItsStatusCode()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext("POST", "/api/v1/teams");

        var handled = await handler.TryHandleAsync(
            httpContext,
            new BadHttpRequestException("Invalid JSON payload.", StatusCodes.Status400BadRequest),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.NotNull(_capturedContext);
        Assert.Equal("Bad Request", _capturedContext.ProblemDetails.Title);
        Assert.Equal("Invalid JSON payload.", _capturedContext.ProblemDetails.Detail);
        Assert.Equal("POST /api/v1/teams", _capturedContext.ProblemDetails.Instance);
    }

    [Fact]
    public async Task TryHandleAsync_MapsKeyNotFoundException_To404()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new KeyNotFoundException("Team not found."),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status404NotFound, httpContext.Response.StatusCode);
        Assert.Equal("Not Found", _capturedContext?.ProblemDetails.Title);
        Assert.Equal("Team not found.", _capturedContext?.ProblemDetails.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_MapsUnauthorizedAccessException_To401()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new UnauthorizedAccessException("sensitive detail"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status401Unauthorized, httpContext.Response.StatusCode);
        Assert.Equal("Unauthorized", _capturedContext?.ProblemDetails.Title);
        Assert.Equal("You are not authorized to access this resource.", _capturedContext?.ProblemDetails.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_HidesInternalErrorMessage_InProduction()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new InvalidOperationException("Database connection string leaked"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.Equal("An unexpected error occurred.", _capturedContext?.ProblemDetails.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_ShowsInternalErrorMessage_InDevelopment()
    {
        _environment.EnvironmentName.Returns(Environments.Development);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new InvalidOperationException("Detailed dev failure"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.Equal("Detailed dev failure", _capturedContext?.ProblemDetails.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_MapsClientCancellation_To499()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var httpContext = CreateHttpContext();
        httpContext.RequestAborted = cts.Token;

        var handled = await handler.TryHandleAsync(
            httpContext,
            new OperationCanceledException(cts.Token),
            cts.Token);

        Assert.True(handled);
        Assert.Equal(499, httpContext.Response.StatusCode);
        await _problemDetailsService.DidNotReceive().TryWriteAsync(Arg.Any<ProblemDetailsContext>());
    }

    [Fact]
    public async Task TryHandleAsync_MapsValidationException_To400WithErrorsExtension()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext();

        var validationEx = new ValidationException(
        [
            new ValidationFailure("Email", "Email is required.")
        ]);

        var handled = await handler.TryHandleAsync(httpContext, validationEx, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.Equal("Validation Failed", _capturedContext?.ProblemDetails.Title);
        Assert.True(_capturedContext?.ProblemDetails.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public async Task TryHandleAsync_MapsPostgresUniqueViolation_To409()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);
        var httpContext = CreateHttpContext();

        var pgEx = new PostgresException("duplicate key", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation);
        var dbEx = new DbUpdateException("Save failed", pgEx);

        var handled = await handler.TryHandleAsync(httpContext, dbEx, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);
        Assert.Equal("Conflict", _capturedContext?.ProblemDetails.Title);
    }

    [Fact]
    public async Task TryHandleAsync_MapsHttpRequestAndTimeoutAndJsonExceptions()
    {
        _environment.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(_problemDetailsService, _logger, _environment);

        var httpCtx = CreateHttpContext();
        await handler.TryHandleAsync(httpCtx, new HttpRequestException("upstream down"), CancellationToken.None);
        Assert.Equal(StatusCodes.Status502BadGateway, httpCtx.Response.StatusCode);

        var timeoutCtx = CreateHttpContext();
        await handler.TryHandleAsync(timeoutCtx, new TimeoutException("timed out"), CancellationToken.None);
        Assert.Equal(StatusCodes.Status504GatewayTimeout, timeoutCtx.Response.StatusCode);

        var jsonCtx = CreateHttpContext();
        await handler.TryHandleAsync(jsonCtx, new JsonException("bad json"), CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, jsonCtx.Response.StatusCode);
    }
}

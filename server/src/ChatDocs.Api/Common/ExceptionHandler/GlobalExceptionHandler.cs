using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ChatDocs.Api.Common.ExceptionHandler;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    private const int StatusClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
        {
            logger.LogWarning(
                exception,
                "Response has already started; cannot handle exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
            return false;
        }

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation(
                "Request was cancelled by the client for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);

            httpContext.Response.StatusCode = StatusClientClosedRequest;
            return true;
        }

        var (statusCode, title, detail) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception occurred for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(
                exception,
                "Request failed with status {StatusCode} for {Method} {Path}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}"
        };
        problemDetails.Extensions.TryAdd("traceId", httpContext.TraceIdentifier);

        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());

            problemDetails.Extensions["errors"] = errors;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private (int StatusCode, string Title, string Detail) MapException(Exception exception) =>
        exception switch
        {
            BadHttpRequestException badRequest => (
                badRequest.StatusCode,
                "Bad Request",
                badRequest.Message),
            ValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation Failed",
                "One or more validation errors occurred."),
            JsonException => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "The request body contains invalid JSON."),
            ArgumentException argumentException => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                argumentException.Message),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "You are not authorized to access this resource."),
            KeyNotFoundException keyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Not Found",
                keyNotFoundException.Message),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "The resource was modified by another request. Please retry."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "A resource with the same unique value already exists."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "The operation references a related resource that does not exist."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.NotNullViolation } } => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "A required value was missing."),
            HttpRequestException => (
                StatusCodes.Status502BadGateway,
                "Bad Gateway",
                environment.IsDevelopment()
                    ? exception.Message
                    : "An upstream service failed to respond properly."),
            TimeoutException => (
                StatusCodes.Status504GatewayTimeout,
                "Gateway Timeout",
                "The request timed out while waiting for an upstream service."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred.")
        };
}

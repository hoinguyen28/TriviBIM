using System.Text.Json;
using BimPlatform.API.Responses;
using BimPlatform.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using BimPlatform.Application.Common.Exceptions;
using ValidationException = BimPlatform.Application.Common.Exceptions.ValidationException;

namespace BimPlatform.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Nobody is there to read an answer.
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var problem = ProblemOf(ex);
        if (problem.Status == StatusCodes.Status500InternalServerError)
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
        else
            _logger.LogInformation("Request refused with {Status}: {Reason}", problem.Status, ex.GetType().Name);

        context.Response.StatusCode = problem.Status!.Value;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, problem.GetType()));
    }

    private static ProblemDetails ProblemOf(Exception ex) => ex switch
    {
        ValidationException invalid => Problems.Validation(invalid.Errors),
        SignInFailedException => Problems.Of(StatusCodes.Status401Unauthorized, "Unauthorized", ex.Message),
        NotFoundException => Problems.Of(StatusCodes.Status404NotFound, "Not Found", ex.Message),
        ConflictException => Problems.Of(StatusCodes.Status409Conflict, "Conflict", ex.Message),
        DomainException => Problems.Of(StatusCodes.Status400BadRequest, "Bad Request", ex.Message),
        FileTooLargeException => Problems.Of(StatusCodes.Status413PayloadTooLarge, "Payload Too Large", ex.Message),
        IncompleteUploadException { InnerException: BadHttpRequestException bad } => ProblemOf(bad),
        IncompleteUploadException => Problems.Of(StatusCodes.Status400BadRequest, "Bad Request", ex.Message),
        BadHttpRequestException bad => Problems.Of(bad.StatusCode, ReasonPhrases.GetReasonPhrase(bad.StatusCode)),
        _ => Problems.Of(StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred.")
    };
}

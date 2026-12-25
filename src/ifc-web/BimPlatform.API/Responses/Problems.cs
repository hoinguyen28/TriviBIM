using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace BimPlatform.API.Responses;

/// <summary>The one format of error answers.</summary>
public static class Problems
{
    public static ProblemDetails Of(int status, string title, string? detail = null)
        => new() { Status = status, Title = title, Detail = detail };

    /// <summary>Gives a body to an answer that has only a status code.</summary>
    public static Task WriteAsync(StatusCodeContext context)
    {
        var response = context.HttpContext.Response;
        var problem = Of(response.StatusCode, ReasonPhrases.GetReasonPhrase(response.StatusCode));
        return response.WriteAsJsonAsync(problem, options: null, "application/problem+json");
    }

    public static ValidationProblemDetails Validation(IEnumerable<KeyValuePair<string, string[]>> errors)
        => new(errors.ToDictionary(e => JsonNamingPolicy.CamelCase.ConvertName(e.Key), e => e.Value))
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = "Validation failed",
            Detail = "One or more validation errors occurred."
        };
}

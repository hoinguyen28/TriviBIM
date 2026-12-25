using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Responses;

/// <summary>The one format of error answers.</summary>
public static class Problems
{
    public static ProblemDetails Of(int status, string title, string? detail = null)
        => new() { Status = status, Title = title, Detail = detail };

    public static ValidationProblemDetails Validation(IEnumerable<KeyValuePair<string, string[]>> errors)
        => new(errors.ToDictionary(e => JsonNamingPolicy.CamelCase.ConvertName(e.Key), e => e.Value))
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = "Validation failed",
            Detail = "One or more validation errors occurred."
        };
}

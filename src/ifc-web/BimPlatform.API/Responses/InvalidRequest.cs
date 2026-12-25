using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BimPlatform.API.Responses;

public static class InvalidRequest
{
    /// <summary>
    /// Names the wrong fields. A body that cannot be read gets no details, because the parser's messages
    /// can quote what was sent.
    /// </summary>
    public static IActionResult Response(ActionContext context)
    {
        var errors = context.ModelState.Where(e => e.Value!.ValidationState == ModelValidationState.Invalid).ToList();
        if (errors.Any(e => e.Key.Length == 0 || e.Key.StartsWith('$') || e.Value!.Errors.Any(x => x.Exception is not null)))
            return new BadRequestObjectResult(Problems.Of(StatusCodes.Status400BadRequest, "Bad Request", "The request body is not valid."));

        return new UnprocessableEntityObjectResult(Problems.Validation(errors.Select(e =>
            KeyValuePair.Create(e.Key, e.Value!.Errors.Select(x => x.ErrorMessage).ToArray()))));
    }
}

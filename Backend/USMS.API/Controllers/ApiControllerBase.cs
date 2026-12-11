using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Shared helpers for controllers: the authenticated user id and the mapping from
    /// service results to HTTP responses.
    /// </summary>
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>The id of the authenticated user taken from the token (never from the request body).</summary>
        protected string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private IActionResult Failure(ErrorKind error, string? message)
        {
            var body = new { message = message ?? "The request could not be completed." };
            return error switch
            {
                ErrorKind.NotFound => NotFound(body),
                ErrorKind.Validation => BadRequest(body),
                ErrorKind.Conflict => Conflict(body),
                ErrorKind.Unauthorized => Unauthorized(body),
                ErrorKind.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
                _ => StatusCode(StatusCodes.Status500InternalServerError, body)
            };
        }

        /// <summary>Converts a result with a value to 200 OK or the matching error response.</summary>
        protected IActionResult ToResponse<T>(Result<T> result) =>
            result.IsSuccess ? Ok(result.Value) : Failure(result.Error, result.Message);

        /// <summary>Converts a result without a value to 204 No Content or the matching error response.</summary>
        protected IActionResult ToResponse(Result result) =>
            result.IsSuccess ? NoContent() : Failure(result.Error, result.Message);

        /// <summary>The response used when the signed-in user has no Student record.</summary>
        protected IActionResult NotAStudent() =>
            StatusCode(StatusCodes.Status403Forbidden, new { message = "Only students can use this function." });

        /// <summary>The response used when the signed-in user has no Employee record.</summary>
        protected IActionResult NotAnEmployee() =>
            StatusCode(StatusCodes.Status403Forbidden, new { message = "Only department employees can use this function." });
    }
}

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace PublicSafetyHub.Base.Results;

public static class ResultExtension
{
    extension<T>(ApplicationResult<T> result)
    {
        public IActionResult ToActionResult()
        {
            if (result.IsSuccess)
            {
                if (typeof(T) == typeof(NoValueResult) || result.Value is null)
                {
                    return new OkResult();
                }

                return new OkObjectResult(result.Value);
            }

            var error = result.Error;
            var status = error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
                _ => StatusCodes.Status500InternalServerError
            };

            var problem = new ProblemDetails { Status = status, Title = error.Message };

            if (error.Code is not null)
            {
                problem.Extensions["code"] = error.Code;
            }

            var response = new ObjectResult(problem) { StatusCode = status };
            response.ContentTypes.Add("application/problem+json");

            return response;
        }
    }
}

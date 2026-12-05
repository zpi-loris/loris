using Loris.Automations;
using Loris.Results;
using Microsoft.AspNetCore.Mvc;

namespace Loris.Controllers.Extensions;

public static class ResponseExtensions
{
    extension(ControllerBase controller)
    {
        public ObjectResult ErrorProblem(Error error)
        {
            var (status, title) = error.Type switch
            {
                ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
                ErrorType.Invalid => (StatusCodes.Status400BadRequest, "Invalid argument"),
                ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
                ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
                ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
                ErrorType.Upstream => (StatusCodes.Status502BadGateway, "Upstream service failed"),
                ErrorType.Authentication => (
                    StatusCodes.Status401Unauthorized,
                    "Authorization failed"
                ),
                ErrorType.Timeout => (
                    StatusCodes.Status504GatewayTimeout,
                    "Upstream service timeout"
                ),
                _ => (StatusCodes.Status500InternalServerError, "An error occurred"),
            };

            var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
                controller.HttpContext,
                statusCode: status,
                title: title,
                detail: error.Description
            );

            var resultProblem = new ResultProblemDetails(problem) { ErrorCode = error.Code };

            return new ObjectResult(resultProblem)
            {
                StatusCode = status,
                ContentTypes = { "application/problem+json" },
            };
        }

        public ObjectResult ValidationProblem(IEnumerable<Error> validationErrors)
        {
            var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
                controller.HttpContext,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation failed",
                detail: "One or more validation errors occurred"
            );

            problem.Extensions.Add(
                "errors",
                validationErrors
                    .GroupBy(e => e.Code)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray())
            );

            return new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" },
            };
        }

        public ObjectResult DuplicateProblem(IEnumerable<AutomationDto> duplicates)
        {
            var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
                controller.HttpContext,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "Validation failed",
                detail: "There are rules with duplicate ID"
            );
            var automationProblem = new AutomationProblemDetails(problem)
            {
                InvalidRules = [.. duplicates.Select(r => new InvalidRule(r.Id, r.Name, []))],
            };

            return new ObjectResult(automationProblem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" },
            };
        }

        public ObjectResult ErrorProblem(IReadOnlyList<AutomationError> errors)
        {
            var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
                controller.HttpContext,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "Validation failed",
                detail: "One or more automation rules failed validation for its fields"
            );

            var automationProblem = new AutomationProblemDetails(problem)
            {
                InvalidRules =
                [
                    .. errors
                        .GroupBy(e => (e.Id, e.Name))
                        .Select(g => new InvalidRule(
                            g.Key.Id,
                            g.Key.Name,
                            [
                                .. g.Select(v => new AutomationFieldError(
                                    v.Pointer,
                                    v.Value,
                                    v.Details
                                )),
                            ]
                        )),
                ],
            };

            return new ObjectResult(automationProblem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" },
            };
        }

        public ActionResult<T> ToActionResult<T>(Result<T> result)
        {
            if (result.IsSuccess)
                return controller.Ok(result.Value);
            return controller.ErrorProblem(result.Error);
        }

        public ActionResult ToActionResult(Result result)
        {
            if (result.IsSuccess)
                return controller.NoContent();
            return controller.ErrorProblem(result.Error);
        }
    }
}

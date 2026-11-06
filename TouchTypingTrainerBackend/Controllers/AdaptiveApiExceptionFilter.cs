using System.Data.Common;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace TouchTypingTrainerBackend.Controllers;

/// <summary>
/// Sanitizes persistence and stored-JSON failures only for adaptive API controllers.
/// </summary>
public class AdaptiveApiExceptionFilter(ILogger<AdaptiveApiExceptionFilter> _logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not DbException && context.Exception is not JsonException
            && context.Exception is not InvalidOperationException)
        {
            return;
        }

        _logger.LogError(context.Exception, "Adaptive API operation failed.");
        var invalidInput = context.Exception is SqlException sql
            && sql.Number is 50000 or 547 or 2601 or 2627 or 8152 or 2628 or 8115;
        var status = invalidInput ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = invalidInput ? "The request could not be saved." : "The adaptive operation could not be completed."
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}

using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace TouchTypingTrainerBackend.Controllers;

/// <summary>Sanitizes persistence errors for telemetry endpoints only.</summary>
public class TypingTelemetryExceptionFilter(ILogger<TypingTelemetryExceptionFilter> _logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not DbException && context.Exception is not InvalidOperationException
            && context.Exception is not ValidationException) return;

        _logger.LogError(context.Exception, "Typing telemetry operation failed.");
        var invalidInput = context.Exception is ValidationException
            || context.Exception is SqlException sql && sql.Number is 50000 or 547 or 2601 or 2627 or 8152 or 2628 or 8115;
        var status = invalidInput ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = invalidInput ? "The telemetry request could not be saved." : "The telemetry operation could not be completed."
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}

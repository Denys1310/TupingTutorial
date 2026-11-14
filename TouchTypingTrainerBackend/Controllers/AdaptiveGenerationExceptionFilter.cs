using System.Data.Common;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Controllers;

/// <summary>No exception internals, provider bodies or credentials are returned or logged.</summary>
public sealed class AdaptiveGenerationExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var (status, code) = context.Exception switch
        {
            AdaptiveGenerationException e => (e.Failure switch
            {
                AdaptiveGenerationFailure.InvalidLayout => 400,
                AdaptiveGenerationFailure.Ineligible => 403,
                AdaptiveGenerationFailure.InsufficientEvidence or AdaptiveGenerationFailure.NoProblematicTargets => 422,
                AdaptiveGenerationFailure.DuplicateBatch or AdaptiveGenerationFailure.InvalidProfile => 409,
                AdaptiveGenerationFailure.InvalidGeneratedBatch => 502,
                _ => 503
            }, e.Failure.ToString()),
            BatchGenerationException e => (e.Failure switch
            {
                BatchGenerationFailure.Timeout => 504,
                BatchGenerationFailure.RateLimited or BatchGenerationFailure.Authentication => 503,
                _ => 502
            }, e.Failure.ToString()),
            OperationCanceledException => (499, "Cancelled"),
            DbException => (503, "PersistenceUnavailable"),
            OptionsValidationException => (503, "GenerationConfigurationUnavailable"),
            InvalidOperationException or JsonException or ArgumentException => (500, "AdaptiveOperationFailed"),
            _ => (500, "AdaptiveOperationFailed")
        };
        var problem = new ProblemDetails { Status = status, Title = "The adaptive operation could not be completed." };
        problem.Extensions["code"] = code;
        context.Result = new ObjectResult(problem) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}

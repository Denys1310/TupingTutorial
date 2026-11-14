using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using TouchTypingTrainerBackend.Controllers;

namespace TouchTypingTrainerBackend.Helpers;

/// <summary>
/// Documents the existing Identity bearer authentication for adaptive operations.
/// </summary>
public class AdaptiveSwaggerOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var controller = context.MethodInfo.DeclaringType;
        if (controller != typeof(AdaptiveExercisesController) && controller != typeof(AdaptiveLearningController)
            && controller != typeof(TypingTelemetryController) && controller != typeof(AdaptiveBatchesController))
        {
            return;
        }

        operation.Security = new List<OpenApiSecurityRequirement>
        {
            new()
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                }] = Array.Empty<string>()
            }
        };
    }
}

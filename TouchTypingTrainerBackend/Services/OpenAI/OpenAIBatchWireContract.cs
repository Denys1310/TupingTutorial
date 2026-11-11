using System.Text.Json;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services.OpenAI;

internal static class OpenAIBatchWireContract
{
    // Transport-only camelCase/string-enum representation of the existing public response model.
    internal static JsonElement Schema { get; } = JsonSerializer.SerializeToElement(new
    {
        type = "object",
        additionalProperties = false,
        required = new[] { "contractVersion", "exercises" },
        properties = new
        {
            contractVersion = new { type = "string", @enum = new[] { BatchGenerationRequest.SupportedContractVersion } },
            exercises = new
            {
                type = "array", minItems = 4, maxItems = 4,
                items = new
                {
                    type = "object", additionalProperties = false,
                    required = new[] { "order", "type", "text" },
                    properties = new
                    {
                        order = new { type = "integer", @enum = new[] { 1, 2, 3, 4 } },
                        type = new { type = "string", @enum = Enum.GetNames<AdaptationExerciseType>() },
                        text = new { type = "string" }
                    }
                }
            }
        }
    });

    internal static BatchGenerationResponse Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        RequireObject(root, "contractVersion", "exercises");
        Require(root.GetProperty("contractVersion").ValueKind == JsonValueKind.String);
        var exercises = root.GetProperty("exercises");
        Require(exercises.ValueKind == JsonValueKind.Array);
        foreach (var exercise in exercises.EnumerateArray())
        {
            RequireObject(exercise, "order", "type", "text");
            Require(exercise.GetProperty("order").TryGetInt32(out _));
            Require(exercise.GetProperty("type").ValueKind == JsonValueKind.String
                && Enum.GetNames<AdaptationExerciseType>().Contains(exercise.GetProperty("type").GetString(), StringComparer.Ordinal));
            Require(exercise.GetProperty("text").ValueKind == JsonValueKind.String);
        }
        return root.Deserialize<BatchGenerationResponse>(BatchGenerationPromptBuilder.JsonOptions)!;
    }

    private static void RequireObject(JsonElement value, params string[] properties)
    {
        Require(value.ValueKind == JsonValueKind.Object);
        var actual = value.EnumerateObject().Select(p => p.Name).ToArray();
        Require(actual.Length == properties.Length && actual.Distinct(StringComparer.Ordinal).Count() == actual.Length
            && properties.All(p => actual.Contains(p, StringComparer.Ordinal)));
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new BatchGenerationException(BatchGenerationFailure.UnexpectedResponse);
    }
}

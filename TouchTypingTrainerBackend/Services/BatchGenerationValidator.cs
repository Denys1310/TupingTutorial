using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public class BatchGenerationValidator : IBatchGenerationValidator
{
    public BatchValidationResult Validate(BatchGenerationRequest? request, BatchGenerationResponse? response)
    {
        var errors = new List<BatchValidationError>();
        void Error(int? order, string code, string message) => errors.Add(new(order, code, message));
        BatchValidationResult Result() => new(Array.AsReadOnly(errors.ToArray()));
        if (request is null) Error(null, "MissingRequest", "The frozen generation request is required.");
        if (response is null) Error(null, "MissingResponse", "The generated batch is required.");
        if (request is null || response is null) return Result();
        if (response.ContractVersion != request.ContractVersion
            || response.ContractVersion != BatchGenerationRequest.SupportedContractVersion)
            Error(null, "ContractVersion", "Response contract version must match supported request version 1.");
        if (response.Exercises is null)
        {
            Error(null, "MissingExercises", "The exercise collection is required.");
            return Result();
        }
        if (response.Exercises.Count != 4) Error(null, "ExerciseCount", "Exactly four exercises are required.");
        foreach (var specification in request.Exercises)
        {
            var count = response.Exercises.Count(e => e is not null && e.Order == specification.Order);
            if (count == 0) Error(specification.Order, "MissingOrder", "The required exercise slot is missing.");
            if (count > 1) Error(specification.Order, "DuplicateOrder", "Each exercise order must occur exactly once.");
        }
        var allowed = request.AllowedCharacters.Select(c => c[0]).ToHashSet();
        // Validate in slot order so diagnostics do not depend on response collection order.
        foreach (var exercise in response.Exercises.OrderBy(e => e?.Order))
        {
            if (exercise is null) { Error(null, "MissingExercise", "Exercise entries cannot be null."); continue; }
            var order = exercise.Order;
            var specification = request.Exercises.SingleOrDefault(s => s.Order == order);
            if (specification is null) Error(order, "InvalidOrder", "Exercise order must be between 1 and 4.");
            else if (exercise.Type != specification.Type) Error(order, "ExerciseType", "Exercise type must match its frozen slot.");
            var text = exercise.Text;
            if (string.IsNullOrEmpty(text)) { Error(order, "EmptyText", "Exercise text is required."); continue; }
            if (text.Length < request.Length.Minimum || text.Length > request.Length.Maximum)
                Error(order, "TextLength", $"Text must contain {request.Length.Minimum}–{request.Length.Maximum} UTF-16 units.");
            if (text.Any(char.IsSurrogate)) Error(order, "Surrogate", "Surrogate code units are unsupported.");
            if (text.Any(c => char.IsWhiteSpace(c) && c != ' ')) Error(order, "Whitespace", "Only ASCII space is permitted whitespace.");
            if (text.Any(c => !allowed.Contains(c))) Error(order, "UnsupportedCharacter", "Text contains characters outside the supplied policy.");
            if (text.Any(c => char.IsPunctuation(c) && !allowed.Contains(c)))
                Error(order, "Punctuation", "Text contains punctuation not permitted by the policy.");
            if (specification is null) continue;
            var tokens = text.Split(' ');
            var structureValid = specification.Type switch
            {
                AdaptationExerciseType.IsolatedCharacters => tokens.All(t => t.Length == 1),
                AdaptationExerciseType.Combinations => tokens.All(t => t.Length == 2),
                AdaptationExerciseType.Words => tokens.All(t => t.Length > 0 && t.All(BatchGenerationRequestMapper.IsWordCharacter)),
                _ => !string.IsNullOrWhiteSpace(text)
            };
            if (!structureValid) Error(order, "Structure", "Text does not match the required token structure for this slot.");
            foreach (var character in specification.RequiredCharacters)
                if (!text.Contains(character, StringComparison.Ordinal)) Error(order, "CharacterCoverage", $"Missing required character '{character}'.");
            foreach (var bigram in specification.RequiredBigrams)
                if (!text.Contains(bigram, StringComparison.Ordinal)) Error(order, "BigramCoverage", $"Missing required adjacent bigram '{bigram}'.");
        }
        return Result();
    }
}

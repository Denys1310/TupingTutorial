using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface IBatchGenerationValidator
{
    BatchValidationResult Validate(BatchGenerationRequest? request, BatchGenerationResponse? response);
}

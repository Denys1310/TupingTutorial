namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving a random test set.
/// </summary>
public class GetRandomTestingMaterialHandler(
    ITestRepository _repo) 
    : IRequestHandler<GetRandomTestingMaterial, TestingMaterial>
{
    /// <summary>
    /// Handles the request to retrieve a random test set.
    /// </summary>
    public async Task<TestingMaterial> Handle(GetRandomTestingMaterial request, CancellationToken cancellationToken)
    {
        var materials = await _repo.GetTestingMaterialsAsync(request.LayoutId);
        var random = new Random();
        var randomIndex = random.Next(materials.Count);

        var randomMaterial = materials[randomIndex];

        return randomMaterial;
    }
}

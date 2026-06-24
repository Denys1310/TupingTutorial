using MediatR;
using System.Runtime.InteropServices;
using TouchTypingTrainerBackend.Entities;
using TouchTypingTrainerBackend.Features.Requests;
using TouchTypingTrainerBackend.Repositories;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetRandomTestingMaterialHandler(
    ITestRepository _repo) 
    : IRequestHandler<GetRandomTestingMaterial, TestingMaterial>
{
    public async Task<TestingMaterial> Handle(GetRandomTestingMaterial request, CancellationToken cancellationToken)
    {
        var materials = await _repo.GetTestingMaterialsAsync(request.LayoutId);
        var random = new Random();
        var randomIndex = random.Next(materials.Count);

        var randomMaterial = materials[randomIndex];

        return randomMaterial;
    }
}

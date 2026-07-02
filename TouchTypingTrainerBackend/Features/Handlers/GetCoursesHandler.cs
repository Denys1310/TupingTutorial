using MediatR;
using TouchTypingTrainerBackend.Entities;
using TouchTypingTrainerBackend.Features.Requests;
using TouchTypingTrainerBackend.Repositories;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetCoursesHandler(
    ICourseRepository _repo) 
    : IRequestHandler<GetCourses, List<Course>>
{
    public async Task<List<Course>> Handle(GetCourses request, CancellationToken cancellationToken)
    {
        return await _repo.GetCoursesAsync();
    }
}

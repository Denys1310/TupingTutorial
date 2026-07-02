using MediatR;
using TouchTypingTrainerBackend.Entities;
using TouchTypingTrainerBackend.Features.Requests;
using TouchTypingTrainerBackend.Repositories;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetCourseByIdHandler(ICourseRepository _repo) : IRequestHandler<GetCourseById, Course>
{
    public async Task<Course> Handle(GetCourseById request, CancellationToken cancellationToken)
    {
        return await _repo.GetCourseByIdAsync(request.CourseId, request.IncludeLessonsWithExercises);
    }
}

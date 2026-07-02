using MediatR;
using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Features.Requests;

public class GetCourses : IRequest<List<Course>>
{
    public GetCourses()
    {
    }
}

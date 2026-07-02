using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetUserIdTest
{
    readonly IHttpContextAccessor _accessorMock = Substitute.For<IHttpContextAccessor>();

    [Fact]
    public async Task Handle_ShouldReturnSpecifiedUserId()
    {
        // arrange
        var userId = "1";

        var context = new DefaultHttpContext();

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId)
            ]));

        _accessorMock
            .HttpContext
            .Returns(context);

        var request = new GetUserId();
        var handler = new GetUserIdHandler(_accessorMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equal(userId, result);

        _accessorMock
            .Received(1)
            .HttpContext
            .User
            .FindFirstValue(ClaimTypes.NameIdentifier);
    }
}

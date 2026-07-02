using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetUserEmailTest
{
    readonly IHttpContextAccessor _accessorMock = Substitute.For<IHttpContextAccessor>();

    [Fact]
    public async Task Handle_ShouldReturnSpecifyedUserEmail()
    {
        var email = "example@gmail.com";

        var context = new DefaultHttpContext();
        
        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Email, email)
            ]));

        _accessorMock
            .HttpContext
            .Returns(context);

        var request = new GetUserEmail();
        var handler = new GetUserEmailHandler(_accessorMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equal(email, result);

        _accessorMock
            .Received(1)
            .HttpContext
            .User
            .FindFirstValue(ClaimTypes.Email);
    }
}

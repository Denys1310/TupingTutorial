using MediatR;
using TouchTypingTrainerBackend.Controllers;


namespace TouchTupingTrainerBackend.Tests.Controllers;

public class TestControllerTest
{
    readonly TestController _controller;
    readonly Mock<IMediator> _mediatorMock;

    public TestControllerTest()
    {
        _mediatorMock = new Mock<IMediator>();

        _controller = new TestController(_mediatorMock.Object);
    }
    readonly List<TestingMaterial> _expectedTests = new List<TestingMaterial>
    {
        new TestingMaterial
        {
            Id = 1,
            Text = "toeu grocg oneu oe8rg"
        },
        new TestingMaterial
        {
            Id = 2,
            Text = "euie euio a.p, eidue"
        },
        new TestingMaterial
        {
            Id = 3,
            Text = "gr,cg.p ;oqenuh 'g.p /'g.pusa r.cgp"
        }
    };

    readonly List<TestingResult> _expectedResults = new List<TestingResult>
    {
        new TestingResult
        {
            Id = 1,
            Accuracy = 97f,
            Speed = 180
        },
        new TestingResult
        {
            Id = 2,
            Accuracy = 78.50f,
            Speed = 280
        },
        new TestingResult
        {
            Id = 3,
            Accuracy = 98.75f,
            Speed = 300
        }
    };

    readonly UserResult _expectedResult = new UserResult
    {
        Accuracy = 97f,
        Speed = 180
    };



    [Fact]
    public async Task GetRandomTestingMaterial_ShouldReturnARandomTestingMaterial()
    {
        // arrange
        var layoutId = 1;

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetRandomTestingMaterial>(), CancellationToken.None))
            .ReturnsAsync(_expectedTests.First);

        // act
        var result = await _controller.GetRandomTestingMaterial(layoutId);

        // assert
        Assert.Contains(result, _expectedTests);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetRandomTestingMaterial>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetTestingResults_ShouldReturnUserTestingResults()
    {
        // arrange
        var userId = "1";

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None))
            .ReturnsAsync(userId);
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserTestingResults>(), CancellationToken.None))
            .ReturnsAsync(_expectedResults);

        // act
        var result = await _controller.GetTestingResults();

        // assert
        result.Should().BeEquivalentTo(_expectedResults);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserTestingResults>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task CompleteTest_WhenUserIsAuthorized_ShouldCompleteTestAndReturnResult()
    {
        // arrange
        var request = new TestCompleteRequest
        {
            TestingMaterial = new TestingMaterial
            {
                Id = 1,
                Text = "huonethu aneusa aoehtudant aosenitheo aonetudh"
            },
            Duration = 35,
            MistakesCount = 1
        };

        var userId = "1";

        _mediatorMock.Setup(m => m.Send(It.IsAny<CalculateUserResult>(), CancellationToken.None))
            .ReturnsAsync(_expectedResult);
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None))
            .ReturnsAsync(userId);

        // act
        var result = await _controller.CompleteTest(request);

        // assert
        result.Should().BeEquivalentTo(_expectedResult);

        _mediatorMock.Verify(m => m.Send(It.IsAny<CalculateUserResult>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<AddUserTestingResult>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task CompleteTest_WhenUserIsUnauthorized_ShouldReturnResult()
    {
        // arrange
        var request = new TestCompleteRequest
        {
            TestingMaterial = new TestingMaterial
            {
                Id = 1,
                Text = "huonethu aneusa aoehtudant aosenitheo aonetudh"
            },
            Duration = 35,
            MistakesCount = 1
        };

        var userId = default(string);

        _mediatorMock.Setup(m => m.Send(It.IsAny<CalculateUserResult>(), CancellationToken.None))
            .ReturnsAsync(_expectedResult);
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None))
            .ReturnsAsync(userId);

        // act
        var result = await _controller.CompleteTest(request);

        // assert
        result.Should().BeEquivalentTo(_expectedResult);

        _mediatorMock.Verify(m => m.Send(It.IsAny<CalculateUserResult>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetGreatestTestingResult>(), CancellationToken.None), Times.Never);
    }
}

using System.Data.Common;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;

namespace TouchTupingTrainerBackend.Tests.Controllers;

public class AdaptiveApiExceptionFilterTest
{
    private sealed class TestDatabaseException : DbException
    {
        internal TestDatabaseException() : base("Sensitive SQL server and procedure information") { }
    }

    [Theory]
    [InlineData("database")]
    [InlineData("json")]
    [InlineData("contract")]
    public void PersistenceFailures_ShouldReturnSanitizedProblem(string kind)
    {
        var context = new ExceptionContext(new ActionContext(new DefaultHttpContext(),
            new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>())
        {
            Exception = kind switch
            {
                "database" => new TestDatabaseException(),
                "json" => new JsonException("Sensitive stored profile data"),
                _ => new InvalidOperationException("Sensitive stored procedure details")
            }
        };
        var filter = new AdaptiveApiExceptionFilter(NullLogger<AdaptiveApiExceptionFilter>.Instance);

        filter.OnException(context);

        Assert.True(context.ExceptionHandled);
        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(500, result.StatusCode);
        var body = JsonSerializer.Serialize(Assert.IsType<ProblemDetails>(result.Value));
        Assert.DoesNotContain("Sensitive", body);
        Assert.DoesNotContain(context.Exception.Message, body);
    }
}

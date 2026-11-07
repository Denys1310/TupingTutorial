using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;

namespace TouchTupingTrainerBackend.Tests.Controllers;

public class TypingTelemetryExceptionFilterTest
{
    internal static SqlException SqlFailure(int number)
    {
        var error = (SqlError)typeof(SqlError).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .Single(c => c.GetParameters().Length == 9).Invoke(new object?[]
            { number, (byte)1, (byte)16, "server", "Sensitive SQL details", "procedure", 1, (uint)0, null });
        var collection = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), true)!;
        typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(collection, new object[] { error });
        return (SqlException)typeof(SqlException).GetMethod("CreateException", BindingFlags.NonPublic | BindingFlags.Static,
            null, new[] { typeof(SqlErrorCollection), typeof(string) }, null)!.Invoke(null, new object[] { collection, "16.0" })!;
    }

    [Theory]
    [InlineData(50000, 400)]
    [InlineData(547, 400)]
    [InlineData(2601, 400)]
    [InlineData(2627, 400)]
    [InlineData(8152, 400)]
    [InlineData(2628, 400)]
    [InlineData(8115, 400)]
    [InlineData(208, 500)]
    public void SqlErrors_ReturnSanitizedStatus(int number, int status)
    {
        var context = new ExceptionContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>()) { Exception = SqlFailure(number) };
        new TypingTelemetryExceptionFilter(NullLogger<TypingTelemetryExceptionFilter>.Instance).OnException(context);
        Assert.True(context.ExceptionHandled);
        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(status, result.StatusCode);
        var details = Assert.IsType<ProblemDetails>(result.Value);
        Assert.DoesNotContain("Sensitive", details.Title);
        Assert.Null(details.Detail);
    }
}

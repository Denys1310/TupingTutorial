using System.Data;

namespace TouchTupingTrainerBackend.Tests.Repositories;

public class UserResultRepositoryTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Insert_AssignsIdAndPreservesParameters(bool testing)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        SqlParameter[] captured = null!;
        var reader = AdaptiveRepositoryTestHelper.CreateReader(1, ("Id", typeof(int), 42));
        helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertNewUserResult", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => captured = p)
            .ReturnsAsync(reader);
        var repo = new UserResultRepository(helper.Object);
        var learning = new LearningResult { Accuracy = 98.5f, Speed = 210, ExerciseId = 7 };
        var test = new TestingResult { Accuracy = 98.5f, Speed = 210 };
        var before = DateOnly.FromDateTime(DateTime.Now);

        if (testing) await repo.AddUserTestingResultAsync("user-a", 9, test);
        else await repo.AddUserLearningResultAsync("user-a", learning);

        var createdAt = testing ? test.CreatedAt : learning.CreatedAt;
        Assert.Equal(42, testing ? test.Id : learning.Id);
        Assert.InRange(createdAt, before, DateOnly.FromDateTime(DateTime.Now));
        Assert.Equal(new[] { "@Accuracy", "@Speed", "@ResultType", "@CreatedAt", "@UserId",
            testing ? "@TestingMaterialId" : "@ExerciseId" }, captured.Select(p => p.ParameterName));
        Assert.Equal(new[] { SqlDbType.Real, SqlDbType.Int, SqlDbType.Int, SqlDbType.Date,
            SqlDbType.NVarChar, SqlDbType.Int }, captured.Select(p => p.SqlDbType));
        Assert.Equal(new object[] { 98.5f, 210, testing ? 1 : 0, createdAt, "user-a", testing ? 9 : 7 },
            captured.Select(p => p.Value));
        Assert.True(reader.IsClosed);
        helper.Verify(h => h.ExecuteReaderAsync("dbo.InsertNewUserResult", It.IsAny<SqlParameter[]>()), Times.Once);
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, "empty")]
    [InlineData(true, "empty")]
    [InlineData(false, "zero")]
    [InlineData(true, "zero")]
    [InlineData(false, "negative")]
    [InlineData(true, "negative")]
    [InlineData(false, "null")]
    [InlineData(true, "null")]
    [InlineData(false, "wrong-type")]
    [InlineData(true, "wrong-type")]
    public async Task Insert_RejectsMissingOrInvalidIdAndDisposesReader(bool testing, string scenario)
    {
        object value = scenario switch
        {
            "negative" => -1,
            "null" => DBNull.Value,
            "wrong-type" => 42L,
            _ => 0
        };
        var reader = AdaptiveRepositoryTestHelper.CreateReader(scenario == "empty" ? 0 : 1,
            ("Id", scenario == "wrong-type" ? typeof(long) : typeof(int), value));
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertNewUserResult", It.IsAny<SqlParameter[]>()))
            .ReturnsAsync(reader);
        var repo = new UserResultRepository(helper.Object);
        var learning = new LearningResult();
        var test = new TestingResult();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => testing
            ? repo.AddUserTestingResultAsync("user-a", 9, test)
            : repo.AddUserLearningResultAsync("user-a", learning));

        Assert.Contains(scenario == "empty" ? "did not return an Id" : "invalid Id", error.Message);
        Assert.Equal(0, testing ? test.Id : learning.Id);
        Assert.True(reader.IsClosed);
    }
}

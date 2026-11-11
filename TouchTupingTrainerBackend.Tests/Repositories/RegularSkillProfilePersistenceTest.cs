using System.Data;
using System.Text.Json;
using Moq.Protected;

namespace TouchTupingTrainerBackend.Tests.Repositories;

public class RegularSkillProfilePersistenceTest
{
    private static AggregatedSkillProfile Profile() => new(3, 2, new[]
    {
        new SourceSkillProfile(0, 1, new[] { new AggregatedCharacterSkill("a", 2, 1, 1), new AggregatedCharacterSkill("b", 1, 0, 1) },
            new[] { new AggregatedCombinationSkill("ab", 1, 1, 1) }, new[] { new AggregatedCharacterConfusion("a", "x", 1, 1) }),
        new SourceSkillProfile(1, 1, new[] { new AggregatedCharacterSkill("a", 1, 0, 1) },
            Array.Empty<AggregatedCombinationSkill>(), Array.Empty<AggregatedCharacterConfusion>())
    });

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 123)]
    [InlineData(true, 0)]
    public async Task Replace_ShouldPreserveContractAndMapResult(bool empty, int expectedSnapshotId)
    {
        var profile = empty ? new AggregatedSkillProfile(null, 0, Array.Empty<SourceSkillProfile>()) : Profile();
        var time = new DateTime(2026, 11, 11, 12, 34, 56, 789);
        var reader = AdaptiveRepositoryTestHelper.CreateReader(1, ("SnapshotId", typeof(int), 456), ("PersistedAt", typeof(DateTime), time));
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        SqlParameter[] captured = null!;
        helper.Setup(h => h.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => captured = p).ReturnsAsync(reader);

        var result = await new SkillStatisticsRepository(helper.Object)
            .ReplaceRegularSkillProfileAsync("user-42", 3, profile, "v1", expectedSnapshotId);

        Assert.Equal(new RegularSkillProfilePersistenceResult(456, time), result);
        Assert.Equal(5, captured.Length);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, "user-42", size: 450);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, 3);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@AlgorithmVersion", SqlDbType.NVarChar, "v1", size: 30);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@ExpectedSnapshotId", SqlDbType.Int, expectedSnapshotId);
        var json = (string)captured.Single(p => p.ParameterName == "@ProfileJson").Value;
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@ProfileJson", SqlDbType.NVarChar, json, size: -1);
        var expectedJson = empty ? """
            {"LayoutId":null,"ContributingSessionCount":0,"Sources":[]}
            """ : """
            {"LayoutId":3,"ContributingSessionCount":2,"Sources":[
              {"ResultType":0,"ContributingSessionCount":1,"Characters":[
                {"Character":"a","TotalAttempts":2,"ErrorCount":1,"ContributingSessionCount":1,"ErrorRate":0.5},
                {"Character":"b","TotalAttempts":1,"ErrorCount":0,"ContributingSessionCount":1,"ErrorRate":0}],
               "Combinations":[{"Bigram":"ab","TotalOccurrences":1,"ErrorOccurrences":1,"ContributingSessionCount":1,"ErrorRate":1}],
               "Confusions":[{"ExpectedCharacter":"a","ActualCharacter":"x","Count":1,"ContributingSessionCount":1}]},
              {"ResultType":1,"ContributingSessionCount":1,"Characters":[
                {"Character":"a","TotalAttempts":1,"ErrorCount":0,"ContributingSessionCount":1,"ErrorRate":0}],
               "Combinations":[],"Confusions":[]}]}
            """;
        Assert.Equal(JsonSerializer.Serialize(JsonDocument.Parse(expectedJson).RootElement), json);
        Assert.True(reader.IsClosed);
        helper.Verify(h => h.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", It.IsAny<SqlParameter[]>()), Times.Once);
        helper.VerifyNoOtherCalls();
    }

    public static IEnumerable<object?[]> InvalidArguments()
    {
        foreach (var user in new[] { null, "", " ", new string('u', 451) })
            yield return new object?[] { user, 3, Profile(), "v1", 0 };
        foreach (var version in new[] { null, "", "\t\r\n", new string('v', 31) })
            yield return new object?[] { "user", 3, Profile(), version, 0 };
        yield return new object?[] { "user", 0, Profile(), "v1", 0 };
        yield return new object?[] { "user", -1, Profile(), "v1", 0 };
        yield return new object?[] { "user", 3, Profile(), "v1", -1 };
        yield return new object?[] { "user", 3, null, "v1", 0 };
        var invalid = new[]
        {
            Profile() with { LayoutId = 4 }, Profile() with { LayoutId = null },
            Profile() with { ContributingSessionCount = -1 }, Profile() with { ContributingSessionCount = 3 },
            Profile() with { Sources = null! }, new AggregatedSkillProfile(3, 0, Array.Empty<SourceSkillProfile>()),
            new AggregatedSkillProfile(null, 0, Profile().Sources),
            Profile() with { Sources = new SourceSkillProfile[] { null! } },
            Profile() with { Sources = new[] { Profile().Sources[0] with { ResultType = 2 } } },
            Profile() with { Sources = new[] { Profile().Sources[0], Profile().Sources[0] } }
        };
        foreach (var profile in invalid) yield return new object?[] { "user", 3, profile, "v1", 0 };
        var source = Profile().Sources[0];
        foreach (var badSource in new[]
        {
            source with { Characters = null! }, source with { Combinations = null! }, source with { Confusions = null! },
            source with { ContributingSessionCount = 0 },
            source with { Characters = new[] { new AggregatedCharacterSkill("a", 0, 0, 1) } },
            source with { Characters = new[] { new AggregatedCharacterSkill("😀", 1, 0, 1) } },
            source with { Characters = source.Characters.Concat(source.Characters).ToArray() },
            source with { Confusions = Array.Empty<AggregatedCharacterConfusion>() },
            source with { Confusions = new[] { new AggregatedCharacterConfusion("a", "a", 1, 1) } },
            source with { Combinations = new[] { new AggregatedCombinationSkill("ax", 1, 0, 1) } },
            source with { Combinations = Array.Empty<AggregatedCombinationSkill>() }
        }) yield return new object?[] { "user", 3, new AggregatedSkillProfile(3, 1, new[] { badSource }), "v1", 0 };
    }

    [Theory]
    [MemberData(nameof(InvalidArguments))]
    public async Task Replace_ShouldRejectInvalidArgumentsBeforeSql(string user, int layout, AggregatedSkillProfile profile, string version, int snapshot)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => new SkillStatisticsRepository(helper.Object)
            .ReplaceRegularSkillProfileAsync(user, layout, profile, version, snapshot));
        helper.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Replace_ShouldPropagateSqlErrors()
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        var error = new InvalidOperationException("SQL concurrency failure");
        helper.Setup(h => h.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", It.IsAny<SqlParameter[]>())).ThrowsAsync(error);
        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => new SkillStatisticsRepository(helper.Object)
            .ReplaceRegularSkillProfileAsync("user", 3, Profile(), "v1", 0));
        Assert.Same(error, actual);
    }

    [Fact]
    public async Task Replace_ShouldCancelBeforeSql()
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new SkillStatisticsRepository(helper.Object)
            .ReplaceRegularSkillProfileAsync("user", 3, Profile(), "v1", 0, new CancellationToken(true)));
        helper.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Replace_ShouldForwardReadCancellationAndDisposeReader()
    {
        using var cts = new CancellationTokenSource();
        var reader = new Mock<DbDataReader>(MockBehavior.Strict);
        reader.Setup(r => r.ReadAsync(cts.Token)).ThrowsAsync(new OperationCanceledException(cts.Token));
        reader.Protected().Setup("Dispose", true, new object[] { true });
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        helper.Setup(h => h.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", It.IsAny<SqlParameter[]>())).ReturnsAsync(reader.Object);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new SkillStatisticsRepository(helper.Object)
            .ReplaceRegularSkillProfileAsync("user", 3, Profile(), "v1", 0, cts.Token));
        reader.Verify(r => r.ReadAsync(cts.Token), Times.Once);
        reader.Protected().Verify("Dispose", Times.Once(), true, new object[] { true });
    }

    [Fact]
    public async Task Replace_ShouldPreserveLargeCountersUnicodeAndDoublePrecision()
    {
        var source = new SourceSkillProfile(0, 1,
            new[] { new AggregatedCharacterSkill("ї", int.MaxValue, 1, 1) },
            new[] { new AggregatedCombinationSkill("її", int.MaxValue - 2, 1, 1) },
            new[] { new AggregatedCharacterConfusion("ї", "x", 1, 1) });
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        string json = null!;
        var reader = AdaptiveRepositoryTestHelper.CreateReader(1,
            ("SnapshotId", typeof(int), 1), ("PersistedAt", typeof(DateTime), DateTime.UtcNow));
        helper.Setup(h => h.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => json = (string)p.Single(x => x.ParameterName == "@ProfileJson").Value)
            .ReturnsAsync(reader);
        await new SkillStatisticsRepository(helper.Object).ReplaceRegularSkillProfileAsync(new string('u', 450), 3,
            new AggregatedSkillProfile(3, 1, new[] { source }), new string('v', 30), int.MaxValue);
        using var document = JsonDocument.Parse(json);
        var character = document.RootElement.GetProperty("Sources")[0].GetProperty("Characters")[0];
        Assert.Equal("ї", character.GetProperty("Character").GetString());
        Assert.Equal(int.MaxValue, character.GetProperty("TotalAttempts").GetInt32());
        Assert.Equal(1d / int.MaxValue, character.GetProperty("ErrorRate").GetDouble());
    }

    [Fact]
    public async Task Replace_WithoutResult_ShouldFailAndDisposeReader()
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        var reader = AdaptiveRepositoryTestHelper.CreateReader(0, ("SnapshotId", typeof(int), 1),
            ("PersistedAt", typeof(DateTime), DateTime.UtcNow));
        helper.Setup(h => h.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", It.IsAny<SqlParameter[]>())).ReturnsAsync(reader);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new SkillStatisticsRepository(helper.Object)
            .ReplaceRegularSkillProfileAsync("user", 3, Profile(), "v1", 0));
        Assert.True(reader.IsClosed);
    }
}

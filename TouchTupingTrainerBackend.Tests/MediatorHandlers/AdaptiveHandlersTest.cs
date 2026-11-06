namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class AdaptiveHandlersTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetAdaptiveExercises_ShouldForwardUserAndFilters(bool useFilters)
    {
        int? layoutId = useFilters ? 1 : null;
        var repo = Substitute.For<IAdaptiveExerciseRepository>();
        var expected = new List<AdaptiveExercise> { new AdaptiveExercise() };
        repo.GetAdaptiveExercisesAsync("user-a", layoutId).Returns(expected);
        var handler = new GetAdaptiveExercisesHandler(repo);

        var result = await handler.Handle(new GetAdaptiveExercises("user-a", layoutId), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetAdaptiveExercisesAsync("user-a", layoutId);
    }

    [Fact]
    public async Task GetAdaptiveExerciseById_ShouldForwardUserAndFilters()
    {

        var repo = Substitute.For<IAdaptiveExerciseRepository>();
        var expected = AdaptiveApiTestData.Exercise();
        repo.GetAdaptiveExerciseByIdAsync("user-a", 1).Returns(expected);
        var handler = new GetAdaptiveExerciseByIdHandler(repo);

        var result = await handler.Handle(new GetAdaptiveExerciseById("user-a", 1), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetAdaptiveExerciseByIdAsync("user-a", 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetAdaptiveExerciseResults_ShouldForwardUserAndFilters(bool useFilters)
    {
        int? adaptiveExerciseId = useFilters ? 1 : null;
        var repo = Substitute.For<IAdaptiveExerciseResultRepository>();
        var expected = new List<AdaptiveExerciseResult> { new AdaptiveExerciseResult() };
        repo.GetAdaptiveExerciseResultsAsync("user-a", adaptiveExerciseId).Returns(expected);
        var handler = new GetAdaptiveExerciseResultsHandler(repo);

        var result = await handler.Handle(new GetAdaptiveExerciseResults("user-a", adaptiveExerciseId), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetAdaptiveExerciseResultsAsync("user-a", adaptiveExerciseId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetUserCharacterSkills_ShouldForwardUserAndFilters(bool useFilters)
    {
        int? layoutId = useFilters ? 1 : null;
        byte? sourceType = useFilters ? (byte)3 : null;
        var repo = Substitute.For<ISkillStatisticsRepository>();
        var expected = new List<UserCharacterSkill> { new UserCharacterSkill() };
        repo.GetUserCharacterSkillsAsync("user-a", layoutId, sourceType).Returns(expected);
        var handler = new GetUserCharacterSkillsHandler(repo);

        var result = await handler.Handle(new GetUserCharacterSkills("user-a", layoutId, sourceType), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetUserCharacterSkillsAsync("user-a", layoutId, sourceType);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetUserCombinationSkills_ShouldForwardUserAndFilters(bool useFilters)
    {
        int? layoutId = useFilters ? 1 : null;
        byte? sourceType = useFilters ? (byte)3 : null;
        var repo = Substitute.For<ISkillStatisticsRepository>();
        var expected = new List<UserCombinationSkill> { new UserCombinationSkill() };
        repo.GetUserCombinationSkillsAsync("user-a", layoutId, sourceType).Returns(expected);
        var handler = new GetUserCombinationSkillsHandler(repo);

        var result = await handler.Handle(new GetUserCombinationSkills("user-a", layoutId, sourceType), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetUserCombinationSkillsAsync("user-a", layoutId, sourceType);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetUserCharacterConfusions_ShouldForwardUserAndFilters(bool useFilters)
    {
        int? layoutId = useFilters ? 1 : null;
        byte? sourceType = useFilters ? (byte)3 : null;
        var repo = Substitute.For<ISkillStatisticsRepository>();
        var expected = new List<UserCharacterConfusion> { new UserCharacterConfusion() };
        repo.GetUserCharacterConfusionsAsync("user-a", layoutId, sourceType).Returns(expected);
        var handler = new GetUserCharacterConfusionsHandler(repo);

        var result = await handler.Handle(new GetUserCharacterConfusions("user-a", layoutId, sourceType), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetUserCharacterConfusionsAsync("user-a", layoutId, sourceType);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetSkillProfileSnapshots_ShouldForwardUserAndFilters(bool useFilters)
    {
        int? layoutId = useFilters ? 1 : null;
        var repo = Substitute.For<ISkillStatisticsRepository>();
        var expected = new List<SkillProfileSnapshot> { new SkillProfileSnapshot() };
        repo.GetSkillProfileSnapshotsAsync("user-a", layoutId).Returns(expected);
        var handler = new GetSkillProfileSnapshotsHandler(repo);

        var result = await handler.Handle(new GetSkillProfileSnapshots("user-a", layoutId), CancellationToken.None);

        Assert.Same(expected, result);
        await repo.Received(1).GetSkillProfileSnapshotsAsync("user-a", layoutId);
    }

    [Fact]
    public async Task GetAdaptiveExerciseById_WhenMissing_ShouldReturnNull()
    {
        var repo = Substitute.For<IAdaptiveExerciseRepository>();
        repo.GetAdaptiveExerciseByIdAsync("user-a", 2).Returns((AdaptiveExercise?)null);
        var handler = new GetAdaptiveExerciseByIdHandler(repo);

        Assert.Null(await handler.Handle(new GetAdaptiveExerciseById("user-a", 2), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAdaptiveExercise_ShouldPreserveRawJsonAndReturnId()
    {
        var repo = Substitute.For<IAdaptiveExerciseRepository>();
        var input = AdaptiveApiTestData.ExerciseRequest();
        repo.InsertAdaptiveExerciseAsync("user-a", Arg.Any<AdaptiveExercise>()).Returns(42);
        var handler = new CreateAdaptiveExerciseHandler(repo);

        Assert.Equal(42, await handler.Handle(new CreateAdaptiveExercise("user-a", input), CancellationToken.None));

        await repo.Received(1).InsertAdaptiveExerciseAsync("user-a", Arg.Is<AdaptiveExercise>(e =>
            e.UserId == "user-a" && e.LayoutId == input.LayoutId && e.StudySet == input.StudySet
            && e.Strategy == input.Strategy && e.StrategyVersion == input.StrategyVersion
            && e.TargetCharacters == input.TargetCharacters.GetRawText()
            && e.TargetCombinations == input.TargetCombinations.GetRawText()
            && e.GenerationParameters == input.GenerationParameters.GetRawText()));
    }

    [Fact]
    public async Task CreateAdaptiveExerciseResult_ShouldCheckOwnershipAndPreserveMetrics()
    {
        var repo = Substitute.For<IAdaptiveExerciseResultRepository>();
        var exercises = Substitute.For<IAdaptiveExerciseRepository>();
        exercises.GetAdaptiveExerciseByIdAsync("user-a", 1).Returns(AdaptiveApiTestData.Exercise());
        repo.InsertAdaptiveExerciseResultAsync("user-a", Arg.Any<AdaptiveExerciseResult>()).Returns(43);
        var input = AdaptiveApiTestData.ResultRequest();
        var handler = new CreateAdaptiveExerciseResultHandler(repo, exercises);

        Assert.Equal(43, await handler.Handle(new CreateAdaptiveExerciseResult("user-a", input), CancellationToken.None));

        Received.InOrder(() =>
        {
            exercises.GetAdaptiveExerciseByIdAsync("user-a", 1);
            repo.InsertAdaptiveExerciseResultAsync("user-a", Arg.Is<AdaptiveExerciseResult>(r =>
                r.UserId == "user-a" && r.AdaptiveExerciseId == input.AdaptiveExerciseId
                && r.Accuracy == input.Accuracy && r.Speed == input.Speed
                && r.StartedAt == input.StartedAt && r.CompletedAt == input.CompletedAt));
        });
    }

    [Theory]
    [InlineData(2)]
    [InlineData(999)]
    public async Task CreateAdaptiveExerciseResult_WhenMissingOrForeign_ShouldNotInsert(int id)
    {
        var repo = Substitute.For<IAdaptiveExerciseResultRepository>();
        var exercises = Substitute.For<IAdaptiveExerciseRepository>();
        exercises.GetAdaptiveExerciseByIdAsync("user-a", id).Returns((AdaptiveExercise?)null);
        var handler = new CreateAdaptiveExerciseResultHandler(repo, exercises);

        Assert.Null(await handler.Handle(new CreateAdaptiveExerciseResult("user-a", AdaptiveApiTestData.ResultRequest(id)), CancellationToken.None));

        await repo.DidNotReceiveWithAnyArgs().InsertAdaptiveExerciseResultAsync(default!, default!);
    }
}

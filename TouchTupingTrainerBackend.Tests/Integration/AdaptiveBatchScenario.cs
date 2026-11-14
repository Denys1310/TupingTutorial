using System.Data;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TouchTypingTrainerBackend.Services.OpenAI;

namespace TouchTupingTrainerBackend.Tests.Integration;

/// <summary>Real service/rebuilder/algorithm/mapper/OpenAI adapter/validator/repositories;
/// fake SQL transport and fake HTTP transport. Does not establish SQL transaction correctness.</summary>
internal sealed class AdaptiveBatchScenario : IDisposable
{
    internal readonly Mock<ISprocHelper> Sql = new(MockBehavior.Strict);
    internal readonly Mock<ISkillStatisticsRepository> Statistics = new(MockBehavior.Strict);
    internal readonly Mock<ITypingTelemetryRepository> Telemetry = new(MockBehavior.Strict);
    internal readonly Dictionary<Guid, DataTable> Saved = new();
    internal readonly List<SkillProfileSnapshot> Snapshots = new();
    internal readonly FakeOpenAI Http = new();
    internal readonly HttpClient Client;
    internal int Lessons = 9, Tests, InsertCalls, Observations = 10;
    internal DateTime SessionCompletedAt = DateTime.UnixEpoch.AddSeconds(1);
    internal bool LayoutExists = true, FailPersistence, NoErrors;
    internal CancellationToken LastSqlToken;
    internal readonly AdaptiveGenerationOptions Policies = new()
    {
        Layouts = new() { [2] = new() { Language = "en", AllowedCharacters = "ab ." } }
    };
    internal readonly IAdaptiveBatchRepository Batches;
    internal readonly IAdaptiveGenerationRepository Inputs;

    internal AdaptiveBatchScenario()
    {
        Client = new(Http);
        Inputs = new AdaptiveGenerationRepository(Sql.Object);
        Batches = new AdaptiveBatchRepository(Sql.Object, new BatchGenerationValidator());
        Sql.Setup(s => s.ExecuteReaderAsync(It.IsAny<string>(), It.IsAny<SqlParameter[]>(), It.IsAny<CancellationToken>()))
            .Returns((string name, SqlParameter[] parameters, CancellationToken token) =>
            {
                LastSqlToken = token;
                token.ThrowIfCancellationRequested();
                object Value(string key) => parameters.Single(p => p.ParameterName == key).Value;
                DataTable result;
                switch (name)
                {
                    case "dbo.SelectAdaptiveGenerationEligibility":
                        result = new(); result.Columns.Add("CompletedLessons", typeof(int)); result.Columns.Add("CompletedTests", typeof(int));
                        result.Rows.Add(Lessons, Tests); break;
                    case "dbo.SelectAdaptiveGenerationLayout":
                        result = new(); result.Columns.Add("Value", typeof(string)); result.Columns.Add("ShiftValue", typeof(string));
                        if (LayoutExists) { result.Rows.Add("a", "b"); result.Rows.Add(".", "."); } break;
                    case "dbo.InsertAdaptiveExerciseBatch":
                        InsertCalls++;
                        if (FailPersistence) throw new FakeDatabaseException();
                        var id = (Guid)Value("@BatchId");
                        if (Saved.ContainsKey(id)) throw new AdaptiveGenerationException(AdaptiveGenerationFailure.DuplicateBatch);
                        result = BatchTable();
                        using (var json = JsonDocument.Parse((string)Value("@ExercisesJson")))
                            foreach (var e in json.RootElement.EnumerateArray())
                                result.Rows.Add(e.GetProperty("Order").GetInt32(), e.GetProperty("Text").GetString(), Value("@UserId"),
                                    Value("@LayoutId"), Value("@Strategy"), Value("@StrategyVersion"), Value("@TargetCharacters"),
                                    Value("@TargetCombinations"), Value("@GenerationParameters"), DateTime.UtcNow,
                                    id, e.GetProperty("Order").GetInt32(), e.GetProperty("Type").GetString());
                        Saved.Add(id, result); break;
                    case "dbo.SelectAdaptiveExerciseBatch":
                        if (!parameters.Any(p => p.ParameterName == "@BatchId"))
                        {
                            result = new(); result.Columns.Add("CreatedAt", typeof(DateTime));
                            var times = Saved.Values.Where(t => (string)t.Rows[0]["UserId"] == (string)Value("@UserId")
                                    && (int)t.Rows[0]["LayoutId"] == (int)Value("@LayoutId"))
                                .Select(t => t.Rows.Cast<DataRow>().Min(r => (DateTime)r["CreatedAt"])).ToArray();
                            result.Rows.Add(times.Length == 0 ? DBNull.Value : times.Max());
                            break;
                        }
                        result = Saved.TryGetValue((Guid)Value("@BatchId"), out var saved)
                            && (string)saved.Rows[0]["UserId"] == (string)Value("@UserId") ? saved : BatchTable(); break;
                    default: throw new InvalidOperationException("Unexpected fake SQL call.");
                }
                return Task.FromResult<DbDataReader>(result.CreateDataReader());
            });
        Statistics.Setup(s => s.GetSkillProfileSnapshotsAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync((string user, int? layout) => Snapshots.Where(s => s.UserId == user && s.LayoutId == layout)
                .OrderByDescending(s => s.Id).ToList());
        Statistics.Setup(s => s.ReplaceRegularSkillProfileAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<AggregatedSkillProfile>(),
            "1", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string user, int layout, AggregatedSkillProfile profile, string version, int expected, CancellationToken token) =>
            {
                token.ThrowIfCancellationRequested();
                var snapshot = new SkillProfileSnapshot { Id = Snapshots.Count + 1, UserId = user, LayoutId = layout,
                    AlgorithmVersion = version, ProfileData = JsonSerializer.Serialize(profile), CreatedAt = DateTime.UtcNow };
                Snapshots.Add(snapshot);
                return new RegularSkillProfilePersistenceResult(snapshot.Id, snapshot.CreatedAt);
            });
        Telemetry.Setup(t => t.GetRegularTypingTelemetryBatchAsync(It.IsAny<string>(), 2, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Page());
    }

    internal IAdaptiveGenerationService Service => WithGenerator(new OpenAIBatchExerciseGenerator(Client,
        Options.Create(new OpenAIBatchOptions { ApiKey = "fake-test-key", Model = "fake-model" }),
        new BatchGenerationPromptBuilder(), new BatchGenerationValidator()));

    internal IAdaptiveGenerationService WithGenerator(IBatchExerciseGenerator generator) => new AdaptiveGenerationService(Inputs, Statistics.Object,
        new RegularSkillProfileRebuilder(Telemetry.Object, Statistics.Object, new ErrorAnalyzer(), new SkillProfileBuilder()),
        new AdaptationEngine(), generator,
        new BatchGenerationValidator(), Batches, Options.Create(Policies));

    internal RegularTypingTelemetryBatch Page()
    {
        var page = new RegularTypingTelemetryBatch { NextAfterSessionId = 1 };
        if (Observations == 0) return new();
        var text = string.Concat(Enumerable.Repeat("ab", Observations));
        var item = new RegularTypingSessionTelemetry { ResultType = 0,
            Session = new() { Id = 1, UserResultId = 1, LayoutId = 2, StartedAt = DateTime.UnixEpoch,
                CompletedAt = SessionCompletedAt, DurationMs = 1000, TextSnapshot = text } };
        void Add(int i, string value) => item.Events.Add(new() { Id = item.Events.Count + 1,
            TypingSessionContextId = 1, SequenceNumber = item.Events.Count, Position = i,
            ExpectedCharacter = text[i].ToString(), ActualCharacter = value, EventType = 0, ElapsedMs = item.Events.Count });
        for (var i = 0; i < text.Length; i++) { if (i == 0 && !NoErrors) Add(i, "x"); Add(i, text[i].ToString()); }
        page.Sessions.Add(item);
        return page;
    }

    internal static DataTable BatchTable()
    {
        var result = new DataTable();
        foreach (var (name, type) in new[] { ("Id", typeof(int)), ("StudySet", typeof(string)), ("UserId", typeof(string)),
            ("LayoutId", typeof(int)), ("Strategy", typeof(string)), ("StrategyVersion", typeof(string)),
            ("TargetCharacters", typeof(string)), ("TargetCombinations", typeof(string)), ("GenerationParameters", typeof(string)),
            ("CreatedAt", typeof(DateTime)), ("BatchId", typeof(Guid)), ("ExerciseOrder", typeof(int)), ("ExerciseType", typeof(string)) })
            result.Columns.Add(name, type);
        return result;
    }

    internal sealed class FakeDatabaseException : DbException { }
    internal sealed class FakeOpenAI : HttpMessageHandler
    {
        internal int Calls;
        internal HttpStatusCode Status = HttpStatusCode.OK;
        internal bool Invalid, Malformed;
        internal Action<CancellationToken>? OnSend;
        internal string? Input;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            OnSend?.Invoke(token);
            token.ThrowIfCancellationRequested();
            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Input = payload.RootElement.GetProperty("input").GetString();
            var texts = new[] { string.Join(" ", Enumerable.Repeat("a", 29)), string.Join(" ", Enumerable.Repeat("ab", 19)),
                string.Join(" ", Enumerable.Repeat("ab", 19)), "ab" + new string('a', 54) };
            var content = JsonSerializer.Serialize(new { contractVersion = "1", exercises = Enum.GetValues<AdaptationExerciseType>()
                .Select((t, i) => new { order = i + 1, type = t.ToString(), text = Invalid ? "bad!" : texts[i] }) });
            var body = Malformed ? "not json" : JsonSerializer.Serialize(new { status = "completed", output = new[] {
                new { type = "message", role = "assistant", status = "completed", content = new[] { new { type = "output_text", text = content } } } } });
            return new(Status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
    public void Dispose() => Client.Dispose();
}

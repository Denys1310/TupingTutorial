-- Deploy dbo.SelectRegularTypingTelemetryBatch first. Run with sqlcmd -b -f 65001.
-- Requires two users, two layouts, an exercise and testing material. Fixtures roll back.
SET NOCOUNT ON;
DECLARE @User nvarchar(450) = (SELECT MIN(Id) FROM dbo.AspNetUsers);
DECLARE @Other nvarchar(450) = (SELECT MAX(Id) FROM dbo.AspNetUsers);
DECLARE @Layout int = (SELECT MIN(Layout_UID) FROM dbo.Layout);
DECLARE @OtherLayout int = (SELECT MAX(Layout_UID) FROM dbo.Layout);
DECLARE @Exercise int = (SELECT MIN(Exercise_UID) FROM dbo.Exercise);
DECLARE @Test int = (SELECT MIN(TestingMaterial_UID) FROM dbo.TestingMaterial);
IF @User IS NULL OR @Other = @User OR @Layout IS NULL OR @OtherLayout = @Layout OR @Exercise IS NULL OR @Test IS NULL
  THROW 51000, 'Two users, two layouts, an exercise and testing material are required.', 1;

-- Invalid parameters must fail before reading data (also exercise explicit NULLs).
DECLARE @Invalid int = 0;
WHILE @Invalid < 9
BEGIN
  BEGIN TRY
    DECLARE @U nvarchar(450) = @User, @L int = @Layout, @Cursor int = 0, @Size int = 2;
    IF @Invalid = 0 SET @U = NULL;
    IF @Invalid = 1 SET @U = N' ';
    IF @Invalid = 2 SET @L = NULL;
    IF @Invalid = 3 SET @L = 0;
    IF @Invalid = 4 SET @Cursor = NULL;
    IF @Invalid = 5 SET @Cursor = -1;
    IF @Invalid = 6 SET @Size = NULL;
    IF @Invalid = 7 SET @Size = 0;
    IF @Invalid = 8 SET @Size = 1001;
    EXEC dbo.SelectRegularTypingTelemetryBatch @U, @L, @Cursor, @Size;
    THROW 51000, 'Invalid parameters were accepted.', 1;
  END TRY
  BEGIN CATCH
    IF ERROR_NUMBER() <> 50000 THROW;
  END CATCH;
  SET @Invalid += 1;
END;

BEGIN TRANSACTION;
BEGIN TRY
  DECLARE @StartCursor int = ISNULL((SELECT MAX(Id) FROM dbo.TypingSessionContext), 0);
  DECLARE @Fixture TABLE (SessionId int, Kind int);
  DECLARE @Kind int = 0;
  -- 0 exercise, 1 test, 2 adaptive, 3 foreign user, 4 other layout,
  -- 5 no events, 6 another eligible test, 7 unsupported regular ResultType.
  WHILE @Kind < 8
  BEGIN
    DECLARE @Owner nvarchar(450) = CASE WHEN @Kind = 3 THEN @Other ELSE @User END;
    DECLARE @FixtureLayout int = CASE WHEN @Kind = 4 THEN @OtherLayout ELSE @Layout END;
    DECLARE @Result int = NULL, @AdaptiveResult int = NULL;
    IF @Kind = 2
    BEGIN
      INSERT dbo.AdaptiveExercise
        (StudySet, UserId, LayoutId, Strategy, StrategyVersion, TargetCharacters, TargetCombinations, GenerationParameters)
        VALUES (N'при', @User, @Layout, N'batch-test', N'1', N'[]', N'[]', N'{}');
      DECLARE @Adaptive int = CONVERT(int, SCOPE_IDENTITY());
      INSERT dbo.AdaptiveExerciseResult (AdaptiveExerciseId, UserId, Accuracy, Speed, StartedAt, CompletedAt)
        VALUES (@Adaptive, @User, 100, 100, '2026-11-06', '2026-11-06');
      SET @AdaptiveResult = CONVERT(int, SCOPE_IDENTITY());
    END
    ELSE
    BEGIN
      INSERT dbo.UserResult (UserFID, ExerciseFID, TestingMaterialFID, ResultType)
        VALUES (@Owner, CASE WHEN @Kind = 0 THEN @Exercise ELSE NULL END,
          CASE WHEN @Kind <> 0 THEN @Test ELSE NULL END,
          CASE WHEN @Kind = 0 THEN 0 WHEN @Kind = 7 THEN 2 ELSE 1 END);
      SET @Result = CONVERT(int, SCOPE_IDENTITY());
    END;
    INSERT dbo.TypingSessionContext
      (UserResultId, AdaptiveExerciseResultId, LayoutId, StartedAt, CompletedAt, DurationMs, TextSnapshot)
      VALUES (@Result, @AdaptiveResult, @FixtureLayout, '2026-11-06', '2026-11-06', 500, N'при');
    DECLARE @Session int = CONVERT(int, SCOPE_IDENTITY());
    INSERT @Fixture VALUES (@Session, @Kind);
    IF @Kind <> 5
    BEGIN
      INSERT dbo.TypingEvent
        (TypingSessionContextId, SequenceNumber, Position, ExpectedCharacter, ActualCharacter, EventType, ElapsedMs)
        VALUES (@Session, 0, 0, N'п', N'п', 0, 100),
          (@Session, 1, 1, N'р', N'и', 0, 200),
          (@Session, 2, 1, N'р', N'т', 0, 300),
          (@Session, 3, 1, N'р', N'р', 0, 400),
          (@Session, 4, 2, N'и', N'и', 0, 500);
    END;
    SET @Kind += 1;
  END;

  DECLARE @Rows TABLE (SessionId int, UserResultId int, LayoutId int, StartedAt datetime2(3),
    CompletedAt datetime2(3), DurationMs bigint, TextSnapshot nvarchar(max), ResultType tinyint,
    Id bigint, TypingSessionContextId int, SequenceNumber int, Position int,
    ExpectedCharacter nvarchar(max), ActualCharacter nvarchar(max), EventType tinyint, ElapsedMs bigint, KeyCode nvarchar(100));
  INSERT @Rows EXEC dbo.SelectRegularTypingTelemetryBatch @User, @Layout, @StartCursor, 2;
  IF (SELECT COUNT(*) FROM @Rows) <> 10
    OR (SELECT COUNT(DISTINCT SessionId) FROM @Rows) <> 2
    OR EXISTS (SELECT 1 FROM @Rows r JOIN @Fixture f ON f.SessionId = r.SessionId WHERE f.Kind NOT IN (0, 1))
    OR (SELECT COUNT(*) FROM @Rows WHERE Position = 1) <> 6
    OR NOT EXISTS (SELECT 1 FROM @Rows WHERE ResultType = 0)
    OR NOT EXISTS (SELECT 1 FROM @Rows WHERE ResultType = 1)
    THROW 51000, 'First page filtering/session bound/complete events failed.', 1;
  DECLARE @Next int = (SELECT MAX(SessionId) FROM @Rows);
  DECLARE @Ids TABLE (Id bigint);
  INSERT @Ids SELECT Id FROM @Rows;
  DELETE FROM @Rows;
  INSERT @Rows EXEC dbo.SelectRegularTypingTelemetryBatch @User, @Layout, @StartCursor, 2;
  IF EXISTS (SELECT Id FROM @Rows EXCEPT SELECT Id FROM @Ids)
    OR EXISTS (SELECT Id FROM @Ids EXCEPT SELECT Id FROM @Rows)
    THROW 51000, 'Pagination is not deterministic.', 1;
  DELETE FROM @Rows;
  INSERT @Rows EXEC dbo.SelectRegularTypingTelemetryBatch @User, @Layout, @Next, 2;
  IF (SELECT COUNT(*) FROM @Rows) <> 5
    OR EXISTS (SELECT 1 FROM @Rows r JOIN @Fixture f ON f.SessionId = r.SessionId WHERE f.Kind <> 6)
    THROW 51000, 'Second page lost events or returned excluded sessions.', 1;
  SET @Next = (SELECT MAX(SessionId) FROM @Rows);
  DELETE FROM @Rows;
  INSERT @Rows EXEC dbo.SelectRegularTypingTelemetryBatch @User, @Layout, @Next, 2;
  IF EXISTS (SELECT 1 FROM @Rows) THROW 51000, 'Final page must be empty.', 1;
  -- Verify the foreign and alternate-layout fixtures are accessible only in their own scope.
  INSERT @Rows EXEC dbo.SelectRegularTypingTelemetryBatch @Other, @Layout, @StartCursor, 100;
  IF (SELECT COUNT(*) FROM @Rows) <> 5
    OR EXISTS (SELECT 1 FROM @Rows r JOIN @Fixture f ON f.SessionId = r.SessionId WHERE f.Kind <> 3)
    THROW 51000, 'Foreign user scope failed.', 1;
  DELETE FROM @Rows;
  INSERT @Rows EXEC dbo.SelectRegularTypingTelemetryBatch @User, @OtherLayout, @StartCursor, 100;
  IF (SELECT COUNT(*) FROM @Rows) <> 5
    OR EXISTS (SELECT 1 FROM @Rows r JOIN @Fixture f ON f.SessionId = r.SessionId WHERE f.Kind <> 4)
    THROW 51000, 'Layout scope failed.', 1;
  -- Actual SQL output is ordered by SessionId, SequenceNumber (visible for inspection).
  EXEC dbo.SelectRegularTypingTelemetryBatch @User, @Layout, @StartCursor, 2;
  ROLLBACK TRANSACTION;
  PRINT 'PASS regular telemetry batch scenarios (fixtures rolled back)';
END TRY
BEGIN CATCH
  IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
  THROW;
END CATCH;

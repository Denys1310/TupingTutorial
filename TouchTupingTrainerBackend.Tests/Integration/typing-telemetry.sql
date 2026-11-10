-- Run with sqlcmd -b -f 65001 against the configured local test database.
-- Requires two existing users, a layout and testing material. All fixtures roll back.
SET NOCOUNT ON;
DECLARE @UserId nvarchar(450) = (SELECT MIN(Id) FROM dbo.AspNetUsers);
DECLARE @OtherUser nvarchar(450) = (SELECT MAX(Id) FROM dbo.AspNetUsers);
DECLARE @LayoutId int = (SELECT MIN(Layout_UID) FROM dbo.Layout);
DECLARE @TestId int = (SELECT MIN(TestingMaterial_UID) FROM dbo.TestingMaterial);
IF @UserId IS NULL OR @OtherUser = @UserId OR @LayoutId IS NULL OR @TestId IS NULL
  THROW 51000, 'Two users, a layout and testing material are required.', 1;

DECLARE @Scenario int = 0;
WHILE @Scenario <= 6
BEGIN
  BEGIN TRANSACTION;
  BEGIN TRY
    DECLARE @Start datetime2(3) = '2026-11-06T12:00:00.123';
    DECLARE @End datetime2(3) = '2026-11-06T12:00:01.456';
    INSERT dbo.UserResult (UserFID, TestingMaterialFID, ResultType)
      VALUES (@UserId, @TestId, 1);
    DECLARE @RegularResult int = CONVERT(int, SCOPE_IDENTITY());
    INSERT dbo.AdaptiveExercise
      (StudySet, UserId, LayoutId, Strategy, StrategyVersion, TargetCharacters, TargetCombinations, GenerationParameters)
      VALUES (N'ї😀', @UserId, @LayoutId, N'telemetry-validation', N'1', N'[]', N'[]', N'{}');
    DECLARE @Exercise int = CONVERT(int, SCOPE_IDENTITY());
    INSERT dbo.AdaptiveExerciseResult
      (AdaptiveExerciseId, UserId, Accuracy, Speed, StartedAt, CompletedAt)
      VALUES (@Exercise, @UserId, 100, 100, @Start, @End);
    DECLARE @AdaptiveResult int = CONVERT(int, SCOPE_IDENTITY());

    IF @Scenario = 1
      EXEC dbo.InsertTypingSessionContext @UserId = @OtherUser, @LayoutId = @LayoutId,
        @StartedAt = @Start, @CompletedAt = @End, @DurationMs = 1333, @TextSnapshot = N'ї😀', @UserResultId = @RegularResult;
    IF @Scenario = 2
      EXEC dbo.InsertTypingSessionContext @UserId = @OtherUser, @LayoutId = @LayoutId,
        @StartedAt = @Start, @CompletedAt = @End, @DurationMs = 1333, @TextSnapshot = N'ї😀', @AdaptiveExerciseResultId = @AdaptiveResult;

    DECLARE @Ids TABLE (Id int);
    DELETE FROM @Ids;
    INSERT @Ids EXEC dbo.InsertTypingSessionContext @UserId = @UserId, @LayoutId = @LayoutId,
      @StartedAt = @Start, @CompletedAt = @End, @DurationMs = 1333, @TextSnapshot = N'ї😀', @UserResultId = @RegularResult;
    DECLARE @SessionId int = (SELECT Id FROM @Ids);
    IF @SessionId IS NULL THROW 51000, 'Missing generated session Id.', 1;
    DELETE FROM @Ids;
    INSERT @Ids EXEC dbo.InsertTypingSessionContext @UserId = @UserId, @LayoutId = @LayoutId,
      @StartedAt = @Start, @CompletedAt = @End, @DurationMs = 1333, @TextSnapshot = N'ї😀', @AdaptiveExerciseResultId = @AdaptiveResult;
    DECLARE @AdaptiveSession int = (SELECT Id FROM @Ids);

    DECLARE @Json nvarchar(max) = N'[
      {"SequenceNumber":2,"Position":1,"ExpectedCharacter":null,"ActualCharacter":null,"EventType":1,"ElapsedMs":200,"KeyCode":null},
      {"SequenceNumber":0,"Position":0,"ExpectedCharacter":"ї😀","ActualCharacter":"ї😀","EventType":0,"ElapsedMs":100,"KeyCode":"KeyЇ"}]';
    IF @Scenario = 3 EXEC dbo.InsertTypingEvents @SessionId, @OtherUser, @Json;
    IF @Scenario = 4 EXEC dbo.InsertTypingEvents @AdaptiveSession, @OtherUser, @Json;

    DECLARE @Counts TABLE (InsertedCount int);
    DELETE FROM @Counts;
    INSERT @Counts EXEC dbo.InsertTypingEvents @SessionId, @UserId, @Json;
    IF (SELECT InsertedCount FROM @Counts) <> 2 THROW 51000, 'Incorrect InsertedCount.', 1;
    DELETE FROM @Counts;
    INSERT @Counts EXEC dbo.InsertTypingEvents @AdaptiveSession, @UserId, @Json;
    IF (SELECT InsertedCount FROM @Counts) <> 2 THROW 51000, 'Incorrect adaptive InsertedCount.', 1;

    IF @Scenario = 5 EXEC dbo.InsertTypingEvents @SessionId, @UserId, @Json;
    IF @Scenario = 6 EXEC dbo.InsertTypingEvents @SessionId, @UserId,
      N'[{"SequenceNumber":1,"Position":0,"EventType":0,"ElapsedMs":300}]';
    IF @Scenario NOT IN (0, 5) THROW 51000, 'Expected rejection did not occur.', 1;

    DECLARE @Sessions TABLE (Id int, UserResultId int, AdaptiveExerciseResultId int, LayoutId int,
      StartedAt datetime2(3), CompletedAt datetime2(3), DurationMs bigint, TextSnapshot nvarchar(max));
    DELETE FROM @Sessions;
    INSERT @Sessions EXEC dbo.SelectTypingSessionContextById @SessionId, @UserId;
    IF NOT EXISTS (SELECT 1 FROM @Sessions WHERE Id = @SessionId AND UserResultId = @RegularResult
      AND AdaptiveExerciseResultId IS NULL AND TextSnapshot = N'ї😀' AND StartedAt = @Start AND CompletedAt = @End)
      THROW 51000, 'Regular session round trip failed.', 1;
    DELETE FROM @Sessions;
    INSERT @Sessions EXEC dbo.SelectTypingSessionContextById @AdaptiveSession, @UserId;
    IF NOT EXISTS (SELECT 1 FROM @Sessions WHERE AdaptiveExerciseResultId = @AdaptiveResult AND UserResultId IS NULL)
      THROW 51000, 'Adaptive session round trip failed.', 1;
    DELETE FROM @Sessions;
    INSERT @Sessions EXEC dbo.SelectTypingSessionContextById @SessionId, @OtherUser;
    INSERT @Sessions EXEC dbo.SelectTypingSessionContextById @AdaptiveSession, @OtherUser;
    INSERT @Sessions EXEC dbo.SelectTypingSessionContextById -1, @UserId;
    IF EXISTS (SELECT 1 FROM @Sessions) THROW 51000, 'Session ownership isolation failed.', 1;

    DECLARE @Events TABLE (Id bigint, TypingSessionContextId int, SequenceNumber int, Position int,
      ExpectedCharacter nvarchar(max), ActualCharacter nvarchar(max), EventType tinyint, ElapsedMs bigint, KeyCode nvarchar(100));
    DELETE FROM @Events;
    INSERT @Events EXEC dbo.SelectTypingEventsBySessionId @SessionId, @OtherUser;
    INSERT @Events EXEC dbo.SelectTypingEventsBySessionId @AdaptiveSession, @OtherUser;
    INSERT @Events EXEC dbo.SelectTypingEventsBySessionId -1, @UserId;
    IF EXISTS (SELECT 1 FROM @Events) THROW 51000, 'Event ownership isolation failed.', 1;
    INSERT @Events EXEC dbo.SelectTypingEventsBySessionId @SessionId, @UserId;
    IF (SELECT COUNT(*) FROM @Events) <> 2 OR NOT EXISTS
      (SELECT 1 FROM @Events WHERE SequenceNumber = 0 AND ActualCharacter = N'ї😀' AND KeyCode = N'KeyЇ')
      OR NOT EXISTS (SELECT 1 FROM @Events WHERE SequenceNumber = 2 AND ExpectedCharacter IS NULL AND ActualCharacter IS NULL AND KeyCode IS NULL)
      THROW 51000, 'Event Unicode/null round trip failed.', 1;
    -- Display the actual procedure result order for inspection.
    EXEC dbo.SelectTypingEventsBySessionId @SessionId, @UserId;
    ROLLBACK TRANSACTION;
    PRINT 'PASS successful regular/adaptive round trips and read isolation (rolled back)';
  END TRY
  BEGIN CATCH
    DECLARE @Error int = ERROR_NUMBER();
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    IF @Scenario IN (0, 5) OR @Error <> 50000 THROW;
    PRINT CONCAT('PASS rejection scenario ', @Scenario, ' (rolled back)');
  END CATCH;
  SET @Scenario += 1;
END;

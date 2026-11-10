-- Run AFTER deploying the updated dbo.InsertTypingEvents, using sqlcmd -b -f 65001.
-- Requires an existing user, layout and testing material. Fixtures always roll back.
SET NOCOUNT ON;
DECLARE @UserId nvarchar(450) = (SELECT MIN(Id) FROM dbo.AspNetUsers);
DECLARE @LayoutId int = (SELECT MIN(Layout_UID) FROM dbo.Layout);
DECLARE @TestId int = (SELECT MIN(TestingMaterial_UID) FROM dbo.TestingMaterial);
IF @UserId IS NULL OR @LayoutId IS NULL OR @TestId IS NULL
  THROW 51000, 'A user, layout and testing material are required.', 1;

DECLARE @Original nvarchar(max) = N'[
 {"SequenceNumber":0,"Position":0,"ExpectedCharacter":"п","ActualCharacter":"п","EventType":0,"ElapsedMs":100,"KeyCode":"KeyG"},
 {"SequenceNumber":1,"Position":1,"ExpectedCharacter":"р","ActualCharacter":"и","EventType":0,"ElapsedMs":200,"KeyCode":null},
 {"SequenceNumber":2,"Position":1,"ExpectedCharacter":"р","ActualCharacter":"т","EventType":0,"ElapsedMs":300,"KeyCode":null},
 {"SequenceNumber":3,"Position":1,"ExpectedCharacter":"р","ActualCharacter":"р","EventType":0,"ElapsedMs":400,"KeyCode":null},
 {"SequenceNumber":4,"Position":2,"ExpectedCharacter":"и","ActualCharacter":"и","EventType":0,"ElapsedMs":500,"KeyCode":null}]';

-- 0 initial upload; 1 reordered replay; 2-12 conflicts; 13 append-only;
-- 14 original plus extra event; 15 subset; 16 empty retry;
-- 17 empty session/read/empty SQL batch; 18 invalid first batch (atomic failure).
DECLARE @Scenario int = 0;
WHILE @Scenario <= 18
BEGIN
  DECLARE @SessionId int = NULL;
  DECLARE @BeforePayload nvarchar(max) = N'[]';
  DECLARE @Before TABLE (Id bigint);
  DELETE FROM @Before;
  BEGIN TRANSACTION;
  BEGIN TRY
    INSERT dbo.UserResult (UserFID, TestingMaterialFID, ResultType)
      VALUES (@UserId, @TestId, 1);
    DECLARE @ResultId int = CONVERT(int, SCOPE_IDENTITY());
    INSERT dbo.TypingSessionContext
      (UserResultId, LayoutId, StartedAt, CompletedAt, DurationMs, TextSnapshot)
      VALUES (@ResultId, @LayoutId, '2026-11-06T12:00:00', '2026-11-06T12:00:01', 1000, N'при');
    SET @SessionId = CONVERT(int, SCOPE_IDENTITY());

    DECLARE @Counts TABLE (InsertedCount int);
    DELETE FROM @Counts;
    IF @Scenario <> 18
    BEGIN
      IF @Scenario = 17
      BEGIN
        IF EXISTS (SELECT 1 FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId)
          THROW 51000, 'New session was not empty.', 1;
        EXEC dbo.SelectTypingEventsBySessionId @SessionId, @UserId;
        INSERT @Counts EXEC dbo.InsertTypingEvents @SessionId, @UserId, N'[]';
        IF (SELECT InsertedCount FROM @Counts) <> 0
          THROW 51000, 'Empty SQL batch must return zero.', 1;
        DELETE FROM @Counts;
      END;
      INSERT @Counts EXEC dbo.InsertTypingEvents @SessionId, @UserId, @Original;
      IF (SELECT InsertedCount FROM @Counts) <> 5
        OR (SELECT COUNT(*) FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId) <> 5
        OR (SELECT COUNT(*) FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId AND Position = 1) <> 3
        THROW 51000, 'Initial upload/repeated positions failed.', 1;
      INSERT @Before SELECT Id FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId;
      SET @BeforePayload = (SELECT * FROM dbo.TypingEvent
        WHERE TypingSessionContextId = @SessionId ORDER BY SequenceNumber
        FOR JSON PATH, INCLUDE_NULL_VALUES);
    END;

    DECLARE @Retry nvarchar(max) = @Original;
    IF @Scenario = 1
      SET @Retry = N'[' + JSON_QUERY(@Original, '$[4]') + N',' + JSON_QUERY(@Original, '$[3]')
        + N',' + JSON_QUERY(@Original, '$[2]') + N',' + JSON_QUERY(@Original, '$[1]')
        + N',' + JSON_QUERY(@Original, '$[0]') + N']';
    IF @Scenario = 2 SET @Retry = JSON_MODIFY(@Retry, '$[1].Position', 2);
    IF @Scenario = 3 SET @Retry = JSON_MODIFY(@Retry, '$[1].ExpectedCharacter', N'Р');
    IF @Scenario = 4 SET @Retry = JSON_MODIFY(@Retry, '$[1].ActualCharacter', N'И');
    IF @Scenario = 5 SET @Retry = JSON_MODIFY(@Retry, '$[1].EventType', 1);
    IF @Scenario = 6 SET @Retry = JSON_MODIFY(@Retry, '$[1].ElapsedMs', 201);
    IF @Scenario = 7 SET @Retry = JSON_MODIFY(@Retry, '$[0].KeyCode', N'keyg');
    IF @Scenario = 8 SET @Retry = JSON_MODIFY(@Retry, '$[1].KeyCode', N'');
    IF @Scenario = 9 SET @Retry = JSON_MODIFY(@Retry, '$[1].ExpectedCharacter', NULL);
    IF @Scenario = 10 SET @Retry = JSON_MODIFY(@Retry, '$[1].ActualCharacter', N'и ');
    IF @Scenario = 11 SET @Retry = JSON_MODIFY(@Retry, '$[0].KeyCode', N'KeyG ');
    IF @Scenario = 12 SET @Retry = JSON_MODIFY(@Retry, '$[4].SequenceNumber', 5);
    DECLARE @Extra nvarchar(max) = N'{"SequenceNumber":5,"Position":2,"ExpectedCharacter":"и","ActualCharacter":"и","EventType":0,"ElapsedMs":600}';
    IF @Scenario = 13 SET @Retry = N'[' + @Extra + N']';
    IF @Scenario = 14 SET @Retry = JSON_MODIFY(@Retry, 'append $', JSON_QUERY(@Extra));
    IF @Scenario = 15 SET @Retry = N'[' + JSON_QUERY(@Original, '$[0]') + N']';
    IF @Scenario = 16 SET @Retry = N'[]';
    IF @Scenario = 18 SET @Retry = JSON_MODIFY(@Original, '$[4].ElapsedMs', 1);

    IF @Scenario IN (0, 1, 17)
    BEGIN
      DELETE FROM @Counts;
      INSERT @Counts EXEC dbo.InsertTypingEvents @SessionId, @UserId, @Retry;
      DECLARE @AfterPayload nvarchar(max) = (SELECT * FROM dbo.TypingEvent
        WHERE TypingSessionContextId = @SessionId ORDER BY SequenceNumber
        FOR JSON PATH, INCLUDE_NULL_VALUES);
      IF (SELECT InsertedCount FROM @Counts) <> 5
        OR CONVERT(varbinary(max), @BeforePayload) <> CONVERT(varbinary(max), @AfterPayload)
        OR EXISTS (SELECT Id FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId EXCEPT SELECT Id FROM @Before)
        OR EXISTS (SELECT Id FROM @Before EXCEPT SELECT Id FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId)
        THROW 51000, 'Replay did not preserve the original rows/count.', 1;
      EXEC dbo.SelectTypingEventsBySessionId @SessionId, @UserId;
      ROLLBACK TRANSACTION;
      PRINT CONCAT('PASS successful scenario ', @Scenario, ' (rolled back)');
    END
    ELSE
    BEGIN
      EXEC dbo.InsertTypingEvents @SessionId, @UserId, @Retry;
      THROW 51000, 'Expected rejection did not occur.', 1;
    END;
  END TRY
  BEGIN CATCH
    DECLARE @Error int = ERROR_NUMBER();
    -- Even a doomed transaction permits reads: check no partial inserts/deletes
    -- before rolling back fixtures. Do not use INSERT EXEC for expected failures.
    DECLARE @Unchanged bit = 1;
    DECLARE @FailedPayload nvarchar(max) = (SELECT * FROM dbo.TypingEvent
      WHERE TypingSessionContextId = @SessionId ORDER BY SequenceNumber
      FOR JSON PATH, INCLUDE_NULL_VALUES);
    IF CONVERT(varbinary(max), @BeforePayload) <> CONVERT(varbinary(max), @FailedPayload)
      SET @Unchanged = 0;
    IF EXISTS (SELECT Id FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId EXCEPT SELECT Id FROM @Before)
      OR EXISTS (SELECT Id FROM @Before EXCEPT SELECT Id FROM dbo.TypingEvent WHERE TypingSessionContextId = @SessionId)
      SET @Unchanged = 0;
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    IF @Error <> 50000 OR @Scenario IN (0, 1, 17) THROW;
    IF @Unchanged = 0 THROW 51000, 'Failed upload changed stored events.', 1;
    PRINT CONCAT('PASS rejected scenario ', @Scenario, '; stored rows unchanged (rolled back)');
  END CATCH;
  SET @Scenario += 1;
END;

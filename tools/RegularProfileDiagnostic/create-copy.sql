SET NOCOUNT ON;
IF DB_ID(N'TypingTutorial_ProfileDiag_20261113') IS NOT NULL THROW 50000, 'Diagnostic database already exists; refusing overwrite.', 1;
BACKUP DATABASE [TypingTutorial] TO DISK=N'C:\Users\sadzu\source\repos\TouchTypingTrainerBackend\tools\RegularProfileDiagnostic\TypingTutorial.copy.bak' WITH COPY_ONLY;
RESTORE DATABASE [TypingTutorial_ProfileDiag_20261113] FROM DISK=N'C:\Users\sadzu\source\repos\TouchTypingTrainerBackend\tools\RegularProfileDiagnostic\TypingTutorial.copy.bak'
WITH MOVE N'TypingTutorial' TO N'C:\Users\sadzu\source\repos\TouchTypingTrainerBackend\tools\RegularProfileDiagnostic\Diagnostic.mdf',
MOVE N'TypingTutorial_log' TO N'C:\Users\sadzu\source\repos\TouchTypingTrainerBackend\tools\RegularProfileDiagnostic\Diagnostic_log.ldf';

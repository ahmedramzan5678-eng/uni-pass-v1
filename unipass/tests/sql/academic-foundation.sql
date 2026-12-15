-- Acceptance check for a uniquely named disposable UniPassTest database after migration.
-- Every fixture is synthetic and the transaction is rolled back.
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE N'UniPassTest[_]%' OR LEN(DB_NAME()) <> 44 THROW 50000, 'Disposable UniPassTest database required.', 1;
IF (SELECT compatibility_level FROM sys.databases WHERE name = DB_NAME()) <> 170
    THROW 50001, 'Expected compatibility level 170.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @run nvarchar(36) = CONVERT(nvarchar(36), NEWID());
    INSERT INTO Teachers (InstitutionalId, DisplayName, Active) VALUES (@run, N'Demo teacher', 1);
    DECLARE @teacher bigint = SCOPE_IDENTITY();
    INSERT INTO CourseOfferings (CourseCode, SectionCode, TermCode) VALUES (N'DEMO', LEFT(@run, 32), N'TEST');
    DECLARE @offering bigint = SCOPE_IDENTITY();
    INSERT INTO TeachingAssignments (TeacherId, CourseOfferingId) VALUES (@teacher, @offering);
    INSERT INTO ClassSessions (TeacherId, CourseOfferingId, ScheduledStartUtc, ScheduledEndUtc)
        VALUES (@teacher, @offering, '2026-12-14T04:00:00', '2026-12-14T05:30:00');
    DECLARE @session bigint = SCOPE_IDENTITY();
    IF NOT EXISTS (SELECT 1 FROM ClassSessions WHERE Id = @session
        AND AttendanceOpensUtc = '2026-12-14T03:30:00' AND AttendanceClosesUtc = '2026-12-14T04:30:00')
        THROW 50002, 'Attendance offsets are incorrect.', 1;

    UPDATE ClassSessions SET CancelledUtc = '2026-12-14T06:00:00', CancelledByTeacherId = @teacher,
        CancellationReason = N'Synthetic cancellation test' WHERE Id = @session;

    INSERT INTO Students (InstitutionalId, DisplayName, Active) VALUES (@run, N'Demo student', 1);
    DECLARE @student bigint = SCOPE_IDENTITY();
    INSERT INTO RfidCards (Identifier, Status) VALUES (CONVERT(binary(16), NEWID()), N'Active');
    DECLARE @card bigint = SCOPE_IDENTITY();
    INSERT INTO CardAssignments (CardId, StudentId, AssignedUtc) VALUES (@card, @student, SYSUTCDATETIME());
    BEGIN TRY
        INSERT INTO CardAssignments (CardId, StudentId, AssignedUtc) VALUES (@card, @student, SYSUTCDATETIME());
        THROW 50003, 'Database accepted two current assignments for one card.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
    END CATCH;
    ROLLBACK TRANSACTION;
    PRINT 'Verified fixed windows, retrospective cancellation and the active card assignment constraint.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;


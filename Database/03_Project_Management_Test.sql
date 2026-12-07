USE AIFreelanceDB;
GO

SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @RoleID INT;
    DECLARE @UserID INT;
    DECLARE @ClientID INT;
    DECLARE @ProjectID INT;
    DECLARE @Deadline DATE = DATEADD(DAY, 30, CAST(GETDATE() AS DATE));

    SELECT @RoleID = RoleID
    FROM dbo.Roles
    WHERE RoleName = 'Client';

    IF @RoleID IS NULL
    BEGIN
        ;THROW 51001, 'Client role is missing. Check the role seed.', 1;
    END;

    -- Temporary account for SQL testing only.
    INSERT INTO dbo.Users
        (RoleID, FullName, Email, PasswordHash, AccountStatus)
    VALUES
        (@RoleID, 'Member 3 Test Client',
         CONCAT('member3-', NEWID(), '@example.com'),
         'TEST_ONLY_NOT_A_LOGIN_HASH', 'Active');

    SET @UserID = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.Clients (UserID, OrganizationName)
    VALUES (@UserID, 'Test AI Solutions');

    SET @ClientID = CAST(SCOPE_IDENTITY() AS INT);

    EXEC dbo.usp_CreateProject
        @ActingUserID = @UserID,
        @Title = 'Customer Support AI Chatbot',
        @Description = 'Build a chatbot to answer customer enquiries.',
        @Budget = 150000.00,
        @Deadline = @Deadline,
        @ProjectID = @ProjectID OUTPUT;

    -- Check the stored values, not just whether execution succeeded.
    IF @ProjectID IS NULL OR NOT EXISTS
    (
        SELECT 1
        FROM dbo.Projects
        WHERE ProjectID = @ProjectID
          AND ClientID = @ClientID
          AND Title = 'Customer Support AI Chatbot'
          AND Description = 'Build a chatbot to answer customer enquiries.'
          AND Budget = 150000.00
          AND PostedDate = CAST(GETDATE() AS DATE)
          AND Deadline = @Deadline
          AND ProjectStatus = 'Open'
    )
    BEGIN
        ;THROW 51002, 'FAIL: Created project does not match expected values.', 1;
    END;

    SELECT
        'PASS: Valid project creation' AS TestResult,
        ProjectID,
        ClientID,
        Title,
        Budget,
        PostedDate,
        Deadline,
        ProjectStatus
    FROM dbo.Projects
    WHERE ProjectID = @ProjectID;

    ROLLBACK TRANSACTION;

    SELECT 'Test records rolled back successfully.' AS CleanupResult;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

-- Test 2: Reject a negative budget.
USE AIFreelanceDB;
GO

SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @RoleID INT;
    DECLARE @UserID INT;
    DECLARE @ClientID INT;
    DECLARE @ProjectID INT;
    DECLARE @ErrorNumber INT;
    DECLARE @ErrorMessage NVARCHAR(4000);
    DECLARE @Deadline DATE =
        DATEADD(DAY, 30, CAST(GETDATE() AS DATE));

    SELECT @RoleID = RoleID
    FROM dbo.Roles
    WHERE RoleName = 'Client';

    IF @RoleID IS NULL
    BEGIN
        ;THROW 51001, 'Client role is missing.', 1;
    END;

    INSERT INTO dbo.Users
        (RoleID, FullName, Email, PasswordHash, AccountStatus)
    VALUES
        (@RoleID, 'Budget Test Client',
         CONCAT('member3-', NEWID(), '@example.com'),
         'TEST_ONLY_NOT_A_LOGIN_HASH', 'Active');

    SET @UserID = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.Clients (UserID, OrganizationName)
    VALUES (@UserID, 'Budget Test Organization');

    SET @ClientID = CAST(SCOPE_IDENTITY() AS INT);

    -- Catch the expected validation error.
    BEGIN TRY
        EXEC dbo.usp_CreateProject
            @ActingUserID = @UserID,
            @Title = 'Negative Budget Test',
            @Description = 'This project must not be created.',
            @Budget = -500.00,
            @Deadline = @Deadline,
            @ProjectID = @ProjectID OUTPUT;
    END TRY
    BEGIN CATCH
        SET @ErrorNumber = ERROR_NUMBER();
        SET @ErrorMessage = ERROR_MESSAGE();
    END CATCH;

    -- A different error does not count as a successful test.
    IF @ErrorNumber IS NULL OR @ErrorNumber <> 50005
    BEGIN
        ;THROW 51003, 'FAIL: Expected budget validation error 50005.', 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Projects
        WHERE ClientID = @ClientID
    )
    BEGIN
        ;THROW 51004, 'FAIL: An invalid project was inserted.', 1;
    END;

    SELECT
        'PASS: Negative budget rejected' AS TestResult,
        @ErrorNumber AS ErrorNumber,
        @ErrorMessage AS ErrorMessage,
        (SELECT COUNT(*)
         FROM dbo.Projects
         WHERE ClientID = @ClientID) AS ProjectsCreated;

    ROLLBACK TRANSACTION;

    SELECT 'Test records rolled back successfully.' AS CleanupResult;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

-- Test 3: Reject a past deadline.
USE AIFreelanceDB;
GO

SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @RoleID INT;
    DECLARE @UserID INT;
    DECLARE @ClientID INT;
    DECLARE @ProjectID INT;
    DECLARE @ErrorNumber INT;
    DECLARE @ErrorMessage NVARCHAR(4000);
    DECLARE @Deadline DATE =
        DATEADD(DAY, -1, CAST(GETDATE() AS DATE));

    SELECT @RoleID = RoleID
    FROM dbo.Roles
    WHERE RoleName = 'Client';

    IF @RoleID IS NULL
    BEGIN
        ;THROW 51001, 'Client role is missing.', 1;
    END;

    INSERT INTO dbo.Users
        (RoleID, FullName, Email, PasswordHash, AccountStatus)
    VALUES
        (@RoleID, 'Deadline Test Client',
         CONCAT('member3-', NEWID(), '@example.com'),
         'TEST_ONLY_NOT_A_LOGIN_HASH', 'Active');

    SET @UserID = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.Clients (UserID, OrganizationName)
    VALUES (@UserID, 'Deadline Test Organization');

    SET @ClientID = CAST(SCOPE_IDENTITY() AS INT);

    BEGIN TRY
        EXEC dbo.usp_CreateProject
            @ActingUserID = @UserID,
            @Title = 'Past Deadline Test',
            @Description = 'This project must not be created.',
            @Budget = 50000.00,
            @Deadline = @Deadline,
            @ProjectID = @ProjectID OUTPUT;
    END TRY
    BEGIN CATCH
        SET @ErrorNumber = ERROR_NUMBER();
        SET @ErrorMessage = ERROR_MESSAGE();
    END CATCH;

    IF @ErrorNumber IS NULL OR @ErrorNumber <> 50006
    BEGIN
        ;THROW 51005, 'FAIL: Expected deadline validation error 50006.', 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Projects
        WHERE ClientID = @ClientID
    )
    BEGIN
        ;THROW 51006, 'FAIL: A project with a past deadline was inserted.', 1;
    END;

    SELECT
        'PASS: Past deadline rejected' AS TestResult,
        @Deadline AS TestedDeadline,
        @ErrorNumber AS ErrorNumber,
        @ErrorMessage AS ErrorMessage,
        (SELECT COUNT(*)
         FROM dbo.Projects
         WHERE ClientID = @ClientID) AS ProjectsCreated;

    ROLLBACK TRANSACTION;

    SELECT 'Test records rolled back successfully.' AS CleanupResult;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

-- Test 4: Reject an inactive client.
USE AIFreelanceDB;
GO

SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @RoleID INT;
    DECLARE @UserID INT;
    DECLARE @ClientID INT;
    DECLARE @ProjectID INT;
    DECLARE @ErrorNumber INT;
    DECLARE @ErrorMessage NVARCHAR(4000);
    DECLARE @Deadline DATE =
        DATEADD(DAY, 30, CAST(GETDATE() AS DATE));

    SELECT @RoleID = RoleID
    FROM dbo.Roles
    WHERE RoleName = 'Client';

    IF @RoleID IS NULL
    BEGIN
        ;THROW 51001, 'Client role is missing.', 1;
    END;

    -- A temporary client whose account is not active.
    INSERT INTO dbo.Users
        (RoleID, FullName, Email, PasswordHash, AccountStatus)
    VALUES
        (@RoleID, 'Inactive Test Client',
         CONCAT('member3-', NEWID(), '@example.com'),
         'TEST_ONLY_NOT_A_LOGIN_HASH', 'Inactive');

    SET @UserID = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.Clients (UserID, OrganizationName)
    VALUES (@UserID, 'Authorization Test Organization');

    SET @ClientID = CAST(SCOPE_IDENTITY() AS INT);

    BEGIN TRY
        EXEC dbo.usp_CreateProject
            @ActingUserID = @UserID,
            @Title = 'Inactive Client Test',
            @Description = 'This project must not be created.',
            @Budget = 50000.00,
            @Deadline = @Deadline,
            @ProjectID = @ProjectID OUTPUT;
    END TRY
    BEGIN CATCH
        SET @ErrorNumber = ERROR_NUMBER();
        SET @ErrorMessage = ERROR_MESSAGE();
    END CATCH;

    IF @ErrorNumber IS NULL OR @ErrorNumber <> 50001
    BEGIN
        ;THROW 51007, 'FAIL: Expected account validation error 50001.', 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Projects
        WHERE ClientID = @ClientID
    )
    BEGIN
        ;THROW 51008, 'FAIL: An inactive client created a project.', 1;
    END;

    SELECT
        'PASS: Inactive client rejected' AS TestResult,
        @ErrorNumber AS ErrorNumber,
        @ErrorMessage AS ErrorMessage,
        (SELECT COUNT(*)
         FROM dbo.Projects
         WHERE ClientID = @ClientID) AS ProjectsCreated;

    ROLLBACK TRANSACTION;

    SELECT 'Test records rolled back successfully.' AS CleanupResult;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO


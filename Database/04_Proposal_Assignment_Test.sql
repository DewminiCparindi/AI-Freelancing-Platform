USE AIFreelanceDB;
GO

-- Check whether the trigger exists and is enabled
SELECT
    name AS TriggerName,
    is_disabled AS IsDisabled
FROM sys.triggers
WHERE name = 'trg_PreventMultipleAcceptedProposals';

-- Check whether any project has multiple accepted proposals
SELECT
    ProjectID,
    COUNT(*) AS AcceptedCount
FROM dbo.Proposals
WHERE ProposalStatus = 'Accepted'
GROUP BY ProjectID
HAVING COUNT(*) > 1;

-- Functional test: prevent two accepted proposals
DECLARE @ClientID INT;
DECLARE @FreelancerID INT;
DECLARE @ProjectID INT;

SELECT TOP 1 @ClientID = ClientID
FROM dbo.Clients;

SELECT TOP 1 @FreelancerID = FreelancerID
FROM dbo.Freelancers;

IF @ClientID IS NULL OR @FreelancerID IS NULL
BEGIN
    PRINT 'TEST FAILED: Client or Freelancer not found.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Projects
    (ClientID, Title, Description, Budget, PostedDate, Deadline, ProjectStatus)
    VALUES
    (@ClientID, 'Temporary Trigger Test',
     'Temporary test project', 50000,
     GETDATE(), DATEADD(DAY, 30, GETDATE()), 'Open');

    SET @ProjectID = SCOPE_IDENTITY();

    INSERT INTO dbo.Proposals
    (ProjectID, FreelancerID, ProposedAmount,
     ProposalDescription, SubmittedDate, ProposalStatus)
    VALUES
    (@ProjectID, @FreelancerID, 40000,
     'First test proposal', GETDATE(), 'Pending'),
    (@ProjectID, @FreelancerID, 45000,
     'Second test proposal', GETDATE(), 'Pending');

    UPDATE dbo.Proposals
    SET ProposalStatus = 'Accepted'
    WHERE ProjectID = @ProjectID
      AND ProposalDescription = 'First test proposal';

    UPDATE dbo.Proposals
    SET ProposalStatus = 'Accepted'
    WHERE ProjectID = @ProjectID
      AND ProposalDescription = 'Second test proposal';

    ROLLBACK TRANSACTION;

    PRINT 'TEST FAILED: Trigger did not prevent duplicate acceptance.';

END TRY
BEGIN CATCH

    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    IF ERROR_MESSAGE() LIKE '%only one accepted proposal%'
        PRINT 'TEST PASSED: Trigger prevented the second acceptance.';
    ELSE
        PRINT 'TEST FAILED: ' + ERROR_MESSAGE();

END CATCH;
GO

-- Test duplicate assignment prevention

DECLARE @ProposalID INT;

SELECT TOP 1 @ProposalID = ProposalID
FROM dbo.Assignments
ORDER BY AssignmentID;

IF @ProposalID IS NOT NULL
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Assignments
        (ProposalID, AgreedAmount, StartDate, EndDate)
        VALUES
        (@ProposalID, 50000, GETDATE(),
         DATEADD(DAY, 30, GETDATE()));

        ROLLBACK TRANSACTION;

        PRINT 'TEST FAILED: Duplicate assignment was allowed.';
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627)
            PRINT 'TEST PASSED: Duplicate assignment was prevented.';
        ELSE
            PRINT 'TEST FAILED: ' + ERROR_MESSAGE();
    END CATCH;
END
ELSE
BEGIN
    PRINT 'TEST NOT RUN: No existing assignment found.';
END;
GO

-- Test invalid proposal amount

DECLARE @ProjectID INT;
DECLARE @FreelancerID INT;

SELECT TOP 1 @ProjectID = ProjectID
FROM dbo.Projects
ORDER BY ProjectID;

SELECT TOP 1 @FreelancerID = FreelancerID
FROM dbo.Freelancers
ORDER BY FreelancerID;

IF @ProjectID IS NULL OR @FreelancerID IS NULL
BEGIN
    PRINT 'TEST NOT RUN: Required records missing.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Proposals
    (ProjectID, FreelancerID, ProposedAmount,
     ProposalDescription, SubmittedDate, ProposalStatus)
    VALUES
    (@ProjectID, @FreelancerID, -5000,
     'Invalid test proposal', GETDATE(), 'Pending');

    ROLLBACK TRANSACTION;

    PRINT 'TEST FAILED: Negative proposal amount allowed.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    IF ERROR_NUMBER() = 547
       AND ERROR_MESSAGE() LIKE '%CK_Proposals_ProposedAmount%'
        PRINT 'TEST PASSED: Negative proposal amount prevented.';
    ELSE
        PRINT 'TEST FAILED: ' + ERROR_MESSAGE();
END CATCH;
GO

-- Test invalid assignment amount

DECLARE @ClientID INT;
DECLARE @FreelancerID INT;
DECLARE @ProjectID INT;
DECLARE @ProposalID INT;

SELECT TOP 1 @ClientID = ClientID
FROM dbo.Clients ORDER BY ClientID;

SELECT TOP 1 @FreelancerID = FreelancerID
FROM dbo.Freelancers ORDER BY FreelancerID;

IF @ClientID IS NULL OR @FreelancerID IS NULL
BEGIN
    PRINT 'TEST NOT RUN: Required records missing.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Projects
    (ClientID, Title, Description, Budget,
     PostedDate, Deadline, ProjectStatus)
    VALUES
    (@ClientID, 'Temporary Amount Test',
     'Temporary test project', 50000,
     GETDATE(), DATEADD(DAY, 30, GETDATE()), 'Open');

    SET @ProjectID = SCOPE_IDENTITY();

    INSERT INTO dbo.Proposals
    (ProjectID, FreelancerID, ProposedAmount,
     ProposalDescription, ProposalStatus)
    VALUES
    (@ProjectID, @FreelancerID, 50000,
     'Temporary test proposal', 'Accepted');

    SET @ProposalID = SCOPE_IDENTITY();

    INSERT INTO dbo.Assignments
    (ProposalID, AgreedAmount, StartDate, EndDate)
    VALUES
    (@ProposalID, -1000, GETDATE(),
     DATEADD(DAY, 30, GETDATE()));

    ROLLBACK TRANSACTION;

    PRINT 'TEST FAILED: Negative assignment amount allowed.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    IF ERROR_NUMBER() = 547
       AND ERROR_MESSAGE() LIKE '%CK_Assignments_AgreedAmount%'
        PRINT 'TEST PASSED: Negative assignment amount prevented.';
    ELSE
        PRINT 'TEST FAILED: ' + ERROR_MESSAGE();
END CATCH;
GO


-- Test invalid assignment dates

DECLARE @ClientID INT;
DECLARE @FreelancerID INT;
DECLARE @ProjectID INT;
DECLARE @ProposalID INT;

SELECT TOP 1 @ClientID = ClientID
FROM dbo.Clients ORDER BY ClientID;

SELECT TOP 1 @FreelancerID = FreelancerID
FROM dbo.Freelancers ORDER BY FreelancerID;

IF @ClientID IS NULL OR @FreelancerID IS NULL
BEGIN
    PRINT 'TEST NOT RUN: Required records missing.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Projects
    (ClientID, Title, Description, Budget,
     PostedDate, Deadline, ProjectStatus)
    VALUES
    (@ClientID, 'Temporary Date Test',
     'Temporary test project', 50000,
     GETDATE(), DATEADD(DAY, 30, GETDATE()), 'Open');

    SET @ProjectID = SCOPE_IDENTITY();

    INSERT INTO dbo.Proposals
    (ProjectID, FreelancerID, ProposedAmount,
     ProposalDescription, ProposalStatus)
    VALUES
    (@ProjectID, @FreelancerID, 50000,
     'Temporary test proposal', 'Accepted');

    SET @ProposalID = SCOPE_IDENTITY();

    INSERT INTO dbo.Assignments
    (ProposalID, AgreedAmount, StartDate, EndDate)
    VALUES
    (@ProposalID, 50000,
     DATEADD(DAY, 10, GETDATE()), GETDATE());

    ROLLBACK TRANSACTION;

    PRINT 'TEST FAILED: Invalid assignment dates allowed.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    IF ERROR_NUMBER() = 547
       AND ERROR_MESSAGE() LIKE '%CK_Assignments_Dates%'
        PRINT 'TEST PASSED: Invalid assignment dates prevented.';
    ELSE
        PRINT 'TEST FAILED: ' + ERROR_MESSAGE();
END CATCH;
GO
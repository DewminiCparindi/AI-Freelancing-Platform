/*
    File: 04_Proposal_Assignment_Sample_Data.sql
    Module: Member 4 - Proposal and Assignment Management

    PURPOSE
    - Add at least 10 meaningful proposal records.
    - Add at least 10 completed assignment records for Member 5's review/payment sample data.
    - Use existing Projects and Freelancers records with dynamic ID lookups.
    - Do not create duplicate Projects, Proposals, or Assignments when rerun.
    - Set Assignments.PaymentStatus to 'Pending'. Member 5's payment trigger is
      responsible for updating this value when payment records are inserted/updated.

    DEPENDENCIES / COORDINATION
    1. Run the common database creation scripts first.
    2. Member 1's Freelancer sample data and Member 3's Project sample data must
       already exist in AIFreelanceDB.
    3. This script deliberately does NOT insert Projects or Freelancers.
    4. It uses 10 existing projects that do not already have an Accepted proposal,
       and 10 different existing freelancers. If there are not enough eligible
       records, it stops with a clear error. Coordinate with Member 3 to load
       at least 10 of his project records before running this script.
    5. The script uses ProposalStatus = 'Accepted' because each completed
       Assignment must be linked to an accepted proposal. It creates only one
       accepted proposal per project, respecting Member 4's trigger.
*/

USE AIFreelanceDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF (SELECT COUNT(*) FROM dbo.Freelancers) < 10
    BEGIN
        THROW 51001,
            'Dependency missing: at least 10 Freelancer records are required. Ask Member 1 to load freelancer sample data.',
            1;
    END;

    /*
       Idempotency guard:
       The sample set is identified by its stable description prefix.
       If this sample set already exists, do not generate another set.
       The inserts below are in one transaction, so a failed run rolls back
       both proposals and assignments together.
    */
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Proposals
        WHERE ProposalDescription LIKE 'M4 review sample proposal:%'
    )
    BEGIN
        PRINT 'Member 4 review sample data already exists. No duplicate rows were inserted.';
    END
    ELSE
    BEGIN
        /*
           Build 10 unique Project/Freelancer pairs.
           ProjectID and FreelancerID are looked up at runtime; no identity IDs
           are hardcoded. Projects already having an Accepted proposal are skipped
           so the one-accepted-proposal-per-project trigger is respected.
        */
        ;WITH ProjectPool AS
    (
        SELECT
            P.ProjectID,
            P.Title,
            P.Budget,
            ROW_NUMBER() OVER (ORDER BY P.ProjectID) AS RowNumber
       FROM dbo.Projects AS P
WHERE P.Title IN
(
    'BrightPath AI Customer Support Chatbot',
    'Digital Solutions AI Ticket Classification',
    'Vertex AI Equipment Anomaly Detection',
    'Northstar Healthcare Appointment Demand Forecast',
    'Ceylon Learning AI Practice Question Generator',
    'GreenLeaf Retail AI Sales Forecasting',
    'Apex Finance AI Transaction Anomaly Review',
    'OceanView Logistics Delivery Model Deployment',
    'Nova Media AI Campaign Content Assistant',
    'Summit Manufacturing Visual Defect Detection'
)
AND NOT EXISTS
        (
            SELECT 1
            FROM dbo.Proposals AS ExistingAccepted
            WHERE ExistingAccepted.ProjectID = P.ProjectID
              AND ExistingAccepted.ProposalStatus = 'Accepted'
        )
    ),
    FreelancerPool AS
    (
        SELECT
            F.FreelancerID,
            ROW_NUMBER() OVER (ORDER BY F.FreelancerID) AS RowNumber
        FROM dbo.Freelancers AS F
INNER JOIN dbo.Users AS U
    ON F.UserID = U.UserID
WHERE U.Email IN
(
    'Dinelfreelancer@example.com',
    'Sarahfreelancer@example.com',
    'Michelfreelancer@example.com',
    'Esalafreelancer@example.com',
    'Janithfreelancer@example.com',
    'Onalifreelancer@example.com',
    'Wasanthafreelancer@example.com',
    'Sahanfreelancer@example.com',
    'Charithfreelancer@example.com',
    'Ihasfreelancer@example.com'
)
    )
    SELECT
        ProjectPool.ProjectID,
        ProjectPool.Title,
        ProjectPool.Budget,
        FreelancerPool.FreelancerID,
        CAST(
            CONCAT(
                'M4 review sample proposal: A tailored delivery plan for ',
                ProjectPool.Title,
                '. The freelancer will complete the agreed AI project work,',
                ' provide progress updates, test the deliverables, and hand',
                ' over the final solution.'
            ) AS VARCHAR(1000)
        ) AS ProposalDescription
    INTO #SamplePairs
    FROM ProjectPool
    INNER JOIN FreelancerPool
        ON FreelancerPool.RowNumber = ProjectPool.RowNumber
    WHERE ProjectPool.RowNumber <= 10
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.Proposals AS ExistingProposal
          WHERE ExistingProposal.ProjectID = ProjectPool.ProjectID
            AND ExistingProposal.FreelancerID = FreelancerPool.FreelancerID
      );

    IF (SELECT COUNT(*) FROM #SamplePairs) < 10
    BEGIN
        DROP TABLE #SamplePairs;

        THROW 51002,
            'Dependency/data issue: 10 eligible existing projects and 10 distinct freelancers are required. Ensure Member 3 project sample data is loaded and that at least 10 projects do not already have accepted proposals.',
            1;
    END;

    /*
       Insert 10 proposals. ProposedAmount is based on each existing project's
       budget (90% of budget, or 10000 when the budget is NULL/zero).
       SubmittedDate is explicitly supplied for consistent sample data.
    */
    INSERT INTO dbo.Proposals
    (
        ProjectID,
        FreelancerID,
        ProposedAmount,
        ProposalDescription,
        SubmittedDate,
        ProposalStatus
    )
    SELECT
        SP.ProjectID,
        SP.FreelancerID,
        CAST(
            CASE
                WHEN SP.Budget IS NOT NULL AND SP.Budget > 0
                    THEN SP.Budget * 0.90
                ELSE 10000.00
            END
            AS DECIMAL(12,2)
        ),
        SP.ProposalDescription,
        DATEADD(DAY, -50, CAST(GETDATE() AS DATE)),
'Accepted'
    FROM #SamplePairs AS SP
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Proposals AS ExistingProposal
        WHERE ExistingProposal.ProjectID = SP.ProjectID
          AND ExistingProposal.FreelancerID = SP.FreelancerID
          AND ExistingProposal.ProposalDescription = SP.ProposalDescription
    );

    /*
       Create completed assignments for the newly inserted sample proposals.
       PaymentStatus remains Pending for Member 5's payment trigger/workflow.
       Dates are in the past so the Completed status is meaningful.
    */
    INSERT INTO dbo.Assignments
    (
        ProposalID,
        AgreedAmount,
        StartDate,
        EndDate,
        AssignmentStatus,
        PaymentStatus
    )
    SELECT
        PR.ProposalID,
        PR.ProposedAmount,
        DATEADD(DAY, -50, CAST(GETDATE() AS DATE)),
        DATEADD(DAY, -31, CAST(GETDATE() AS DATE)),
        'Completed',
        'Pending'
    FROM dbo.Proposals AS PR
    INNER JOIN #SamplePairs AS SP
        ON SP.ProjectID = PR.ProjectID
       AND SP.FreelancerID = PR.FreelancerID
       AND SP.ProposalDescription = PR.ProposalDescription
    WHERE PR.ProposalStatus = 'Accepted'
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.Assignments AS ExistingAssignment
          WHERE ExistingAssignment.ProposalID = PR.ProposalID
      );

        DROP TABLE #SamplePairs;
    END;

IF
(
    SELECT COUNT(*)
    FROM dbo.Proposals
    WHERE ProposalDescription LIKE
        'M4 review sample proposal:%'
) <> 10
OR
(
    SELECT COUNT(*)
    FROM dbo.Assignments A
    INNER JOIN dbo.Proposals P
        ON A.ProposalID = P.ProposalID
    WHERE P.ProposalDescription LIKE
        'M4 review sample proposal:%'
      AND P.ProposalStatus = 'Accepted'
      AND A.AssignmentStatus = 'Completed'
) <> 10
BEGIN
    THROW 51003,
        'Incomplete Member 4 sample dataset.',
        1;
END;
-- Synchronize completed sample project statuses

UPDATE P
SET P.ProjectStatus = 'Completed'
FROM dbo.Projects P
INNER JOIN dbo.Proposals PR
    ON P.ProjectID = PR.ProjectID
INNER JOIN dbo.Assignments A
    ON PR.ProposalID = A.ProposalID
WHERE PR.ProposalDescription LIKE
    'M4 review sample proposal:%'
AND PR.ProposalStatus = 'Accepted'
AND A.AssignmentStatus = 'Completed';
COMMIT TRANSACTION;

    PRINT 'Member 4 proposal and completed assignment sample data inserted successfully.';
END TRY
BEGIN CATCH
    IF OBJECT_ID('tempdb..#SamplePairs') IS NOT NULL
        DROP TABLE #SamplePairs;

    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

/* Verification: show the sample proposals and their assignments. */
SELECT
    PR.ProposalID,
    PR.ProjectID,
    P.Title AS ProjectTitle,
    PR.FreelancerID,
    PR.ProposedAmount,
    PR.ProposalStatus,
    A.AssignmentID,
    A.AgreedAmount,
    A.StartDate,
    A.EndDate,
    A.AssignmentStatus,
    A.PaymentStatus
FROM dbo.Proposals AS PR
INNER JOIN dbo.Projects AS P
    ON P.ProjectID = PR.ProjectID
INNER JOIN dbo.Assignments AS A
    ON A.ProposalID = PR.ProposalID
WHERE PR.ProposalDescription LIKE 'M4 review sample proposal:%'
ORDER BY PR.ProposalID;
GO

/* Verification counts for Member 5's review/payment sample data. */
SELECT
    COUNT(*) AS TotalSampleProposals,
    COUNT(A.AssignmentID) AS TotalSampleAssignments,
    SUM(CASE WHEN A.AssignmentStatus = 'Completed' THEN 1 ELSE 0 END)
        AS CompletedSampleAssignments,
    SUM(CASE WHEN A.PaymentStatus = 'Pending' THEN 1 ELSE 0 END)
        AS PendingPaymentAssignments
FROM dbo.Proposals AS PR
LEFT JOIN dbo.Assignments AS A
    ON A.ProposalID = PR.ProposalID
WHERE PR.ProposalDescription LIKE 'M4 review sample proposal:%';
GO

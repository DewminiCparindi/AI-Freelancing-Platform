-- =============================================
-- PUSL2019 Information Management & Retrieval
-- Group 75 - AI Freelancing Platform
-- Member 5 - Payment and Review Management
-- Permanent Sample Data
-- =============================================

USE AIFreelanceDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DROP TABLE IF EXISTS #SampleAssignments;

BEGIN TRY
    BEGIN TRANSACTION;

-- Section 1: Verify Required Parent Records
SELECT 'Users' AS TableName, COUNT(*) AS RecordCount
FROM dbo.Users

UNION ALL

SELECT 'Clients', COUNT(*) FROM dbo.Clients

UNION ALL

SELECT 'Freelancers', COUNT(*) FROM dbo.Freelancers

UNION ALL

SELECT 'Projects', COUNT(*) FROM dbo.Projects

UNION ALL

SELECT 'Proposals', COUNT(*) FROM dbo.Proposals

UNION ALL

SELECT 'Assignments', COUNT(*) FROM dbo.Assignments;

SELECT
    A.AssignmentID,
    A.AgreedAmount,
    A.EndDate,
    C.UserID AS ClientUserID,
    F.UserID AS FreelancerUserID,
    F.FreelancerID,
    ROW_NUMBER() OVER (
        ORDER BY A.AssignmentID
    ) AS RowNumber
INTO #SampleAssignments
FROM dbo.Assignments A
INNER JOIN dbo.Proposals P
    ON A.ProposalID = P.ProposalID
INNER JOIN dbo.Projects PR
    ON P.ProjectID = PR.ProjectID
INNER JOIN dbo.Clients C
    ON PR.ClientID = C.ClientID
INNER JOIN dbo.Freelancers F
    ON P.FreelancerID = F.FreelancerID
WHERE P.ProposalDescription LIKE
    'M4 review sample proposal:%'
AND P.ProposalStatus = 'Accepted'
AND A.AssignmentStatus = 'Completed';

-- Validate required assignment records

IF (SELECT COUNT(*) FROM #SampleAssignments) <> 10
BEGIN
    THROW 52001,
        'Exactly 10 completed Member 4 sample assignments are required.',
        1;
END;

-- Validate agreed amounts and assignment details

IF EXISTS
(
    SELECT 1
    FROM #SampleAssignments
    WHERE AgreedAmount IS NULL
       OR AgreedAmount < 0.02
       OR EndDate IS NULL
       OR EndDate > CAST(GETDATE() AS DATE)
       OR ClientUserID = FreelancerUserID
)
BEGIN
    THROW 52002,
        'Invalid assignment details detected.',
        1;
END;

-- Prevent conflicts with existing payments

IF EXISTS
(
    SELECT 1
    FROM dbo.Payments P
    INNER JOIN #SampleAssignments A
        ON P.AssignmentID = A.AssignmentID
    WHERE P.TransactionReference IS NULL
       OR P.TransactionReference NOT LIKE 'M5-SAMPLE-%'
)
BEGIN
    THROW 52003,
        'Existing non-sample payments detected.',
        1;
END;

-- Section 2: Payment Sample Data

INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
SELECT
    AssignmentID,
    AgreedAmount,
    GETDATE(),
    'Bank Transfer',
    'Completed',
    'M5-SAMPLE-01-01'
FROM #SampleAssignments
WHERE RowNumber = 1
AND NOT EXISTS
(
    SELECT 1
    FROM dbo.Payments
    WHERE TransactionReference = 'M5-SAMPLE-01-01'
);

-- Assignment 2: First installment (40%)

INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
SELECT
    AssignmentID,
    ROUND(AgreedAmount * 0.40, 2),
    GETDATE(),
    'Card',
    'Completed',
    'M5-SAMPLE-02-01'
FROM #SampleAssignments
WHERE RowNumber = 2
AND NOT EXISTS
(
    SELECT 1
    FROM dbo.Payments
    WHERE TransactionReference = 'M5-SAMPLE-02-01'
);

-- Assignment 2: Remaining installment (60%)

INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
SELECT
    AssignmentID,
    AgreedAmount - ROUND(AgreedAmount * 0.40, 2),
    GETDATE(),
    'Card',
    'Completed',
    'M5-SAMPLE-02-02'
FROM #SampleAssignments
WHERE RowNumber = 2
AND NOT EXISTS
(
    SELECT 1
    FROM dbo.Payments
    WHERE TransactionReference = 'M5-SAMPLE-02-02'
);

-- Remaining sample payments: Assignments 3 to 10

INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
SELECT
    A.AssignmentID,
    CASE
        WHEN V.RowNumber = 7 AND V.SequenceNo = 1
            THEN ROUND(A.AgreedAmount * 0.50, 2)
        WHEN V.RowNumber = 7 AND V.SequenceNo = 2
            THEN A.AgreedAmount - ROUND(A.AgreedAmount * 0.50, 2)
        ELSE A.AgreedAmount
    END,
    GETDATE(),
    V.PaymentMethod,
    V.PaymentStatus,
    V.TransactionReference
FROM #SampleAssignments A
INNER JOIN
(
    VALUES
    (3, 1, 'Digital Wallet', 'Completed', 'M5-SAMPLE-03-01'),
    (4, 1, 'Bank Transfer', 'Completed', 'M5-SAMPLE-04-01'),
    (5, 1, 'Card', 'Failed', 'M5-SAMPLE-05-01'),
    (5, 2, 'Bank Transfer', 'Completed', 'M5-SAMPLE-05-02'),
    (6, 1, 'Digital Wallet', 'Completed', 'M5-SAMPLE-06-01'),
    (7, 1, 'Bank Transfer', 'Completed', 'M5-SAMPLE-07-01'),
    (7, 2, 'Card', 'Completed', 'M5-SAMPLE-07-02'),
    (8, 1, 'Card', 'Completed', 'M5-SAMPLE-08-01'),
    (9, 1, 'Bank Transfer', 'Pending', 'M5-SAMPLE-09-01'),
    (9, 2, 'Digital Wallet', 'Completed', 'M5-SAMPLE-09-02'),
    (10, 1, 'Card', 'Failed', 'M5-SAMPLE-10-01'),
    (10, 2, 'Bank Transfer', 'Completed', 'M5-SAMPLE-10-02')
) AS V
(
    RowNumber,
    SequenceNo,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
ON A.RowNumber = V.RowNumber
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Payments P
    WHERE P.TransactionReference = V.TransactionReference
);


-- Section 3: Review Sample Data
INSERT INTO dbo.Reviews
(
    AssignmentID,
    ReviewerID,
    RevieweeID,
    Rating,
    Comment,
    ReviewDate
)
SELECT
    A.AssignmentID,
    A.ClientUserID,
    A.FreelancerUserID,
    V.Rating,
    V.Comment,
    GETDATE()
FROM #SampleAssignments A
INNER JOIN
(
    VALUES
    (1, 5, 'Excellent work and timely project delivery.'),
    (2, 4, 'Good communication and reliable service.'),
    (3, 5, 'High-quality AI solution that met our requirements.'),
    (4, 4, 'Professional service with minor improvements needed.'),
    (5, 5, 'Outstanding technical knowledge and support.'),
    (6, 3, 'Satisfactory work with room for improvement.'),
    (7, 5, 'Excellent results and clear documentation.'),
    (8, 4, 'Good quality work and responsive communication.'),
    (9, 5, 'Successfully delivered all project requirements.'),
    (10, 4, 'Reliable freelancer and a positive experience.')
) AS V (RowNumber, Rating, Comment)
ON A.RowNumber = V.RowNumber
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Reviews R
    WHERE R.AssignmentID = A.AssignmentID
      AND R.ReviewerID = A.ClientUserID
      AND R.RevieweeID = A.FreelancerUserID
);

-- Section 4: Sample Data Verification

-- Verify sample payments

SELECT *
FROM dbo.Payments
WHERE TransactionReference LIKE 'M5-SAMPLE-%'
ORDER BY TransactionReference;

-- Verify payment counts by status

SELECT
    PaymentStatus,
    COUNT(*) AS TotalPayments
FROM dbo.Payments
WHERE TransactionReference LIKE 'M5-SAMPLE-%'
GROUP BY PaymentStatus;

-- Verify assignment payment statuses

SELECT
    A.AssignmentID,
    A.AgreedAmount,
    A.AssignmentStatus,
    A.PaymentStatus
FROM dbo.Assignments A
INNER JOIN #SampleAssignments S
    ON A.AssignmentID = S.AssignmentID;

-- Verify sample reviews

SELECT R.*
FROM dbo.Reviews R
INNER JOIN #SampleAssignments S
    ON R.AssignmentID = S.AssignmentID
   AND R.ReviewerID = S.ClientUserID
   AND R.RevieweeID = S.FreelancerUserID;

-- Verify average freelancer ratings

SELECT
    FreelancerID,
    dbo.fn_GetAverageFreelancerRating(FreelancerID)
        AS AverageRating
FROM #SampleAssignments;
-- Validate total sample payments

IF
(
    SELECT COUNT(*)
    FROM dbo.Payments P
    INNER JOIN #SampleAssignments S
        ON P.AssignmentID = S.AssignmentID
    WHERE P.TransactionReference LIKE 'M5-SAMPLE-%'
) <> 15
BEGIN
    THROW 52004,
        'Expected 15 sample payments.',
        1;
END;

-- Validate completed payment totals and statuses

IF EXISTS
(
    SELECT 1
    FROM #SampleAssignments S
    INNER JOIN dbo.Assignments A
        ON S.AssignmentID = A.AssignmentID
    OUTER APPLY
    (
        SELECT SUM(P.Amount) AS TotalPaid
        FROM dbo.Payments P
        WHERE P.AssignmentID = A.AssignmentID
          AND P.PaymentStatus = 'Completed'
    ) T
    WHERE ISNULL(T.TotalPaid, 0) <> S.AgreedAmount
       OR ISNULL(A.PaymentStatus, '') <> 'Paid'
)
BEGIN
    THROW 52005,
        'Assignment payment verification failed.',
        1;
END;

-- Validate review count

IF
(
    SELECT COUNT(*)
    FROM dbo.Reviews R
    INNER JOIN #SampleAssignments S
        ON R.AssignmentID = S.AssignmentID
       AND R.ReviewerID = S.ClientUserID
       AND R.RevieweeID = S.FreelancerUserID
) <> 10
BEGIN
    THROW 52006,
        'Expected 10 sample reviews.',
        1;
END;

COMMIT TRANSACTION;

DROP TABLE #SampleAssignments;

PRINT 'Member 5 sample data completed successfully.';

END TRY
BEGIN CATCH

    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    DROP TABLE IF EXISTS #SampleAssignments;

    THROW;

END CATCH;
GO
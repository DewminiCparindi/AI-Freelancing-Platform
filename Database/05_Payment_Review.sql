-- PUSL2019 Information Management & Retrieval
-- Group 75 - AI Freelancing Platform
-- Member 5 - Payment and Review Management
-- =============================================

USE AIFreelanceDB;
GO

-- Payment Status Trigger
CREATE OR ALTER TRIGGER dbo.trg_UpdateAssignmentPaymentStatus
ON dbo.Payments
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AffectedAssignments TABLE
    (
        AssignmentID INT PRIMARY KEY
    );

    INSERT INTO @AffectedAssignments (AssignmentID)
    SELECT AssignmentID FROM inserted
    UNION
    SELECT AssignmentID FROM deleted;
    -- Calculate total completed payments
DECLARE @PaymentTotals TABLE
(
    AssignmentID INT PRIMARY KEY,
    TotalPaid DECIMAL(38,2)
);

INSERT INTO @PaymentTotals (AssignmentID, TotalPaid)
SELECT
    A.AssignmentID,
    SUM(COALESCE(P.Amount, 0))
FROM @AffectedAssignments A
LEFT JOIN dbo.Payments P
    ON A.AssignmentID = P.AssignmentID
    AND P.PaymentStatus = 'Completed'
GROUP BY A.AssignmentID;
-- Update assignment payment status
UPDATE A
SET A.PaymentStatus =
    CASE
        WHEN A.AgreedAmount IS NULL
            THEN 'Pending'

        WHEN T.TotalPaid >= A.AgreedAmount
            THEN 'Paid'

        WHEN T.TotalPaid > 0
            THEN 'Partially Paid'

        ELSE 'Pending'
    END
FROM dbo.Assignments A
INNER JOIN @PaymentTotals T
    ON A.AssignmentID = T.AssignmentID;

END;
GO

-- Average Freelancer Rating Function

CREATE OR ALTER FUNCTION dbo.fn_GetAverageFreelancerRating
(
    @FreelancerID INT
)
RETURNS DECIMAL(4,2)
AS
BEGIN

    DECLARE @AverageRating DECIMAL(4,2);

    -- Calculate average rating here

SELECT @AverageRating = AVG(CAST(R.Rating AS DECIMAL(10,2)))
FROM dbo.Reviews R
INNER JOIN dbo.Freelancers F
    ON R.RevieweeID = F.UserID
    INNER JOIN dbo.Assignments A
    ON R.AssignmentID = A.AssignmentID
INNER JOIN dbo.Proposals P
    ON A.ProposalID = P.ProposalID
    AND P.FreelancerID = F.FreelancerID
INNER JOIN dbo.Projects PR
    ON P.ProjectID = PR.ProjectID
INNER JOIN dbo.Clients C
    ON PR.ClientID = C.ClientID
    AND R.ReviewerID = C.UserID
WHERE F.FreelancerID = @FreelancerID;    
RETURN @AverageRating;

END;
GO
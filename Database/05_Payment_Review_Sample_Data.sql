-- =============================================
-- PUSL2019 Information Management & Retrieval
-- Group 75 - AI Freelancing Platform
-- Member 5 - Payment and Review Management
-- Permanent Sample Data
-- =============================================

USE AIFreelanceDB;
GO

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
    A.AssignmentStatus,
    A.PaymentStatus,
    PR.Title AS ProjectTitle,
    C.UserID AS ClientUserID,
    F.UserID AS FreelancerUserID,
    F.FreelancerID
FROM dbo.Assignments A
INNER JOIN dbo.Proposals P
    ON A.ProposalID = P.ProposalID
INNER JOIN dbo.Projects PR
    ON P.ProjectID = PR.ProjectID
INNER JOIN dbo.Clients C
    ON PR.ClientID = C.ClientID
INNER JOIN dbo.Freelancers F
    ON P.FreelancerID = F.FreelancerID
ORDER BY A.AssignmentID;


-- Section 2: Payment Sample Data

-- Insert 10 meaningful payment records
-- Use valid AssignmentIDs from the common database
-- Calculate payment amounts using AgreedAmount
-- Include Completed, Pending and Failed payments
-- Use unique transaction references
-- Verify assignment payment status after insertion


-- Section 3: Review Sample Data


-- Section 4: Sample Data Verification
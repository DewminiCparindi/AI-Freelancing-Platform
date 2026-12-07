USE AIFreelanceDB;
GO

-- Member 6: Admin, Reporting and Analytics
-- Sample complaint data for development and testing.
-- Requires the related test users and assignment.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ClientUserID INT;
DECLARE @FreelancerUserID INT;
DECLARE @AssignmentID INT;
DECLARE @AssignmentCount INT;

-- Find test users dynamically.

SELECT @ClientUserID = UserID
FROM dbo.Users
WHERE Email = 'testclient@example.com';

SELECT @FreelancerUserID = UserID
FROM dbo.Users
WHERE Email = 'testfreelancer@example.com';

IF @ClientUserID IS NULL OR @FreelancerUserID IS NULL
BEGIN
    THROW 50001, 'Required test users do not exist.', 1;
END;

-- Find the assignment belonging to the test project.

SELECT
    @AssignmentID = MIN(a.AssignmentID),
    @AssignmentCount = COUNT(*)
FROM dbo.Assignments a
INNER JOIN dbo.Proposals p
    ON a.ProposalID = p.ProposalID
INNER JOIN dbo.Projects pr
    ON p.ProjectID = pr.ProjectID
INNER JOIN dbo.Clients c
    ON pr.ClientID = c.ClientID
INNER JOIN dbo.Freelancers f
    ON p.FreelancerID = f.FreelancerID
WHERE pr.Title = 'Test - AI Chatbot Development'
    AND c.UserID = @ClientUserID
    AND f.UserID = @FreelancerUserID;

IF @AssignmentCount <> 1
BEGIN
    THROW 50002, 'Exactly one matching test assignment is required.', 1;
END;

-- Insert sample complaints without creating duplicates.

BEGIN TRANSACTION;

INSERT INTO dbo.Complaints
(
    UserID,
    AssignmentID,
    Description,
    ComplaintDate,
    ComplaintStatus
)
SELECT
    s.UserID,
    @AssignmentID,
    s.Description,
    GETDATE(),
    s.ComplaintStatus
FROM
(
    VALUES
    (@ClientUserID,
     'Test - Delay in project progress updates.',
     'Pending'),

    (@FreelancerUserID,
     'Test - Client requirements are unclear.',
     'Pending'),

    (@ClientUserID,
     'Test - Chatbot responses contain errors.',
     'Pending'),

    (@FreelancerUserID,
     'Test - Additional work requested outside agreed scope.',
     'Under Review'),

    (@ClientUserID,
     'Test - Communication response time is too slow.',
     'Under Review'),

    (@FreelancerUserID,
     'Test - Milestone payment has been delayed.',
     'Under Review'),

    (@ClientUserID,
     'Test - Requested chatbot features are incomplete.',
     'Resolved'),

    (@FreelancerUserID,
     'Test - Required project documents were unavailable.',
     'Resolved'),

    (@ClientUserID,
     'Test - Chatbot interface design issue.',
     'Resolved'),

    (@FreelancerUserID,
     'Test - Project access permission issue.',
     'Resolved')

) AS s(UserID, Description, ComplaintStatus)

WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Complaints c WITH (UPDLOCK, HOLDLOCK)
    WHERE c.UserID = s.UserID
        AND c.AssignmentID = @AssignmentID
        AND c.Description = s.Description
);

DECLARE @InsertedCount INT = @@ROWCOUNT;

COMMIT TRANSACTION;

SELECT @InsertedCount AS NewlyInsertedComplaints;

-- Verify sample complaint statistics.

SELECT
    ComplaintStatus,
    COUNT(*) AS TotalComplaints
FROM dbo.Complaints
WHERE AssignmentID = @AssignmentID
    AND UserID IN (@ClientUserID, @FreelancerUserID)
    AND Description LIKE 'Test - %'
GROUP BY ComplaintStatus;

GO
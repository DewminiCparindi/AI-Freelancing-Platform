-- =============================================
-- PUSL2019 Information Management & Retrieval
-- Group 75 - AI Freelancing Platform
-- Member 5 - Payment and Review Management
-- Payment Trigger and Function Testing
-- =============================================

USE AIFreelanceDB;
GO

-- Section 1: Temporary Test Data
SET XACT_ABORT ON;

BEGIN TRANSACTION;
-- Create temporary roles
INSERT INTO dbo.Roles (RoleName)
VALUES ('Client'), ('Freelancer');

DECLARE @ClientRoleID INT;
DECLARE @FreelancerRoleID INT;

SELECT @ClientRoleID = RoleID
FROM dbo.Roles
WHERE RoleName = 'Client';

SELECT @FreelancerRoleID = RoleID
FROM dbo.Roles
WHERE RoleName = 'Freelancer';
-- Create temporary users
INSERT INTO dbo.Users
(
    RoleID,
    FullName,
    Email,
    PasswordHash
)
VALUES
(
    @ClientRoleID,
    'Test Client',
    'testclient@example.com',
    'TestHashOnly'
),
(
    @FreelancerRoleID,
    'Test Freelancer',
    'testfreelancer@example.com',
    'TestHashOnly'
);

DECLARE @ClientUserID INT;
DECLARE @FreelancerUserID INT;

SELECT @ClientUserID = UserID
FROM dbo.Users
WHERE Email = 'testclient@example.com';

SELECT @FreelancerUserID = UserID
FROM dbo.Users
WHERE Email = 'testfreelancer@example.com';
-- Create temporary client profile
INSERT INTO dbo.Clients
(
    UserID,
    OrganizationName,
    ContactNumber
)
VALUES
(
    @ClientUserID,
    'Test AI Company',
    '0770000000'
);

DECLARE @ClientID INT;

SET @ClientID = SCOPE_IDENTITY();

-- Create temporary freelancer profile
INSERT INTO dbo.Freelancers
(
    UserID,
    Biography,
    HourlyRate,
    ExperienceYears
)
VALUES
(
    @FreelancerUserID,
    'Test AI and Machine Learning Developer',
    2500.00,
    3
);

DECLARE @FreelancerID INT;

SET @FreelancerID = SCOPE_IDENTITY();

-- Create temporary AI project
INSERT INTO dbo.Projects
(
    ClientID,
    Title,
    Description,
    Budget,
    PostedDate,
    Deadline,
    ProjectStatus
)
VALUES
(
    @ClientID,
    'AI Customer Support Chatbot',
    'Develop an AI-powered customer support chatbot.',
    50000.00,
    CAST(GETDATE() AS DATE),
    DATEADD(DAY, 30, CAST(GETDATE() AS DATE)),
    'Open'
);

DECLARE @ProjectID INT;

SET @ProjectID = SCOPE_IDENTITY();

-- Create temporary freelancer proposal
INSERT INTO dbo.Proposals
(
    ProjectID,
    FreelancerID,
    ProposedAmount,
    ProposalDescription,
    SubmittedDate,
    ProposalStatus
)
VALUES
(
    @ProjectID,
    @FreelancerID,
    50000.00,
    'Develop and deliver an AI customer support chatbot.',
    CAST(GETDATE() AS DATE),
    'Accepted'
);

DECLARE @ProposalID INT;

SET @ProposalID = SCOPE_IDENTITY();


-- Create temporary assignment
INSERT INTO dbo.Assignments
(
    ProposalID,
    AgreedAmount,
    StartDate,
    EndDate,
    AssignmentStatus,
    PaymentStatus
)
VALUES
(
    @ProposalID,
    50000.00,
    CAST(GETDATE() AS DATE),
    DATEADD(DAY, 30, CAST(GETDATE() AS DATE)),
    'In Progress',
    'Pending'
);

DECLARE @AssignmentID INT;

SET @AssignmentID = SCOPE_IDENTITY();


-- Section 2: Payment Trigger Testing

-- Test Case 01: Pending payment
INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
VALUES
(
    @AssignmentID,
    10000.00,
    GETDATE(),
    'Bank Transfer',
    'Pending',
    'TEST-PAY-001'
);

-- Verify assignment payment status
SELECT
    'Test Case 01 - Pending Payment' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Test Case 02: Failed payment
INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
VALUES
(
    @AssignmentID,
    5000.00,
    GETDATE(),
    'Bank Transfer',
    'Failed',
    'TEST-PAY-002'
);

-- Verify assignment payment status
SELECT
    'Test Case 02 - Failed Payment' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Test Case 03: Partial completed payment
INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
VALUES
(
    @AssignmentID,
    20000.00,
    GETDATE(),
    'Bank Transfer',
    'Completed',
    'TEST-PAY-003'
);

-- Verify assignment payment status
SELECT
    'Test Case 03 - Partial Payment' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Test Case 04: Full completed payment
INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
VALUES
(
    @AssignmentID,
    30000.00,
    GETDATE(),
    'Bank Transfer',
    'Completed',
    'TEST-PAY-004'
);

-- Verify assignment payment status
SELECT
    'Test Case 04 - Full Payment' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Test Case 05: Update completed payment
UPDATE dbo.Payments
SET Amount = 15000.00
WHERE TransactionReference = 'TEST-PAY-004'
AND AssignmentID = @AssignmentID;

-- Verify assignment payment status
SELECT
    'Test Case 05 - Update Payment' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Test Case 06: Delete completed payments
DELETE FROM dbo.Payments
WHERE AssignmentID = @AssignmentID
AND TransactionReference IN
(
    'TEST-PAY-003',
    'TEST-PAY-004'
);

-- Verify assignment payment status
SELECT
    'Test Case 06 - Delete Payment' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Test Case 07: Multiple payment records
INSERT INTO dbo.Payments
(
    AssignmentID,
    Amount,
    PaymentDate,
    PaymentMethod,
    PaymentStatus,
    TransactionReference
)
VALUES
(
    @AssignmentID,
    25000.00,
    GETDATE(),
    'Bank Transfer',
    'Completed',
    'TEST-PAY-005'
),
(
    @AssignmentID,
    25000.00,
    GETDATE(),
    'Bank Transfer',
    'Completed',
    'TEST-PAY-006'
);
-- Verify assignment payment status
SELECT
    'Test Case 07 - Multiple Payments' AS TestCase,
    AssignmentID,
    AgreedAmount,
    PaymentStatus
FROM dbo.Assignments
WHERE AssignmentID = @AssignmentID;

-- Section 3: Average Freelancer Rating Function Testing

-- Test 01: Freelancer without reviews

SELECT
    'Test 01 - No Reviews' AS TestCase,
    @FreelancerID AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(@FreelancerID)
        AS ActualRating,
    CAST(NULL AS DECIMAL(4,2)) AS ExpectedRating;

    -- Test 02: Single Rating

INSERT INTO dbo.Reviews
(
    AssignmentID,
    ReviewerID,
    RevieweeID,
    Rating,
    Comment,
    ReviewDate
)

VALUES
(
    @AssignmentID,
    @ClientUserID,
    @FreelancerUserID,
    5,
    'Excellent AI chatbot development service.',
    GETDATE()
);
SELECT
    'Test 02 - Single Rating' AS TestCase,
    @FreelancerID AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(@FreelancerID)
        AS ActualRating,
    CAST(5.00 AS DECIMAL(4,2)) AS ExpectedRating;

    -- Test 03: Two Ratings

INSERT INTO dbo.Reviews
(
    AssignmentID,
    ReviewerID,
    RevieweeID,
    Rating,
    Comment,
    ReviewDate
)
VALUES
(
    @AssignmentID,
    @ClientUserID,
    @FreelancerUserID,
    4,
    'Good service and communication.',
    GETDATE()
);
SELECT
    'Test 03 - Two Ratings' AS TestCase,
    @FreelancerID AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(@FreelancerID)
        AS ActualRating,
    CAST(4.50 AS DECIMAL(4,2)) AS ExpectedRating;

    -- Test 04: Three Ratings and Rounding

INSERT INTO dbo.Reviews
(
    AssignmentID,
    ReviewerID,
    RevieweeID,
    Rating,
    Comment,
    ReviewDate
)
VALUES
(
    @AssignmentID,
    @ClientUserID,
    @FreelancerUserID,
    5,
    'Excellent quality and timely delivery.',
    GETDATE()
);
SELECT
    'Test 04 - Three Ratings' AS TestCase,
    @FreelancerID AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(@FreelancerID)
        AS ActualRating,
    CAST(4.67 AS DECIMAL(4,2)) AS ExpectedRating;

    -- Test 05: Reverse-Direction Review

INSERT INTO dbo.Reviews
(
    AssignmentID,
    ReviewerID,
    RevieweeID,
    Rating,
    Comment,
    ReviewDate
)
VALUES
(
    @AssignmentID,
    @FreelancerUserID,
    @ClientUserID,
    2,
    'Client communication could be improved.',
    GETDATE()
);
SELECT
    'Test 05 - Reverse-Direction Review' AS TestCase,
    @FreelancerID AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(@FreelancerID)
        AS ActualRating,
    CAST(4.67 AS DECIMAL(4,2)) AS ExpectedRating;

    -- Test 06: Nonexistent Freelancer

SELECT
    'Test 06 - Nonexistent Freelancer' AS TestCase,
    -1 AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(-1)
        AS ActualRating,
    CAST(NULL AS DECIMAL(4,2)) AS ExpectedRating;

    -- Test 07: Unrelated Client Review

-- Create unrelated user
INSERT INTO dbo.Users
(
    RoleID,
    FullName,
    Email,
    PasswordHash,
    AccountStatus
)
VALUES
(
    @ClientRoleID,
    'Unrelated Test Client',
    'unrelatedclient@example.com',
    'TestHashOnly',
    'Active'
);

DECLARE @UnrelatedClientUserID INT = SCOPE_IDENTITY();

-- Create unrelated client profile
INSERT INTO dbo.Clients
(
    UserID,
    OrganizationName,
    ContactNumber
)
VALUES
(
    @UnrelatedClientUserID,
    'Test Organization',
    '0770000000'
);

-- Insert unrelated review
INSERT INTO dbo.Reviews
(
    AssignmentID,
    ReviewerID,
    RevieweeID,
    Rating,
    Comment,
    ReviewDate
)
VALUES
(
    @AssignmentID,
    @UnrelatedClientUserID,
    @FreelancerUserID,
    1,
    'Invalid review from an unrelated client.',
    GETDATE()
);

-- Verify average rating
SELECT
    'Test 07 - Unrelated Client Review' AS TestCase,
    @FreelancerID AS FreelancerID,
    dbo.fn_GetAverageFreelancerRating(@FreelancerID)
        AS ActualRating,
    CAST(4.67 AS DECIMAL(4,2)) AS ExpectedRating;

-- Section 4: Transaction Rollback

IF @@TRANCOUNT > 0
BEGIN
    ROLLBACK TRANSACTION;

    PRINT 'Temporary test records rolled back successfully.';
END;

SELECT @@TRANCOUNT AS OpenTransactions;


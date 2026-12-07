USE AIFreelanceDB;
GO

-- Member 6: Admin, Reporting and Analytics
-- User-defined function: Complaint resolution rate

CREATE OR ALTER FUNCTION dbo.fn_GetComplaintResolutionRate()
RETURNS DECIMAL(5,2)
AS
BEGIN
    DECLARE @TotalComplaints INT;
    DECLARE @ResolvedComplaints INT;

    SELECT @TotalComplaints = COUNT(*)
    FROM dbo.Complaints;

    SELECT @ResolvedComplaints = COUNT(*)
    FROM dbo.Complaints
    WHERE ComplaintStatus = 'Resolved';

    IF @TotalComplaints = 0
        RETURN 0.00;

    RETURN CAST(
        (@ResolvedComplaints * 100.0) / @TotalComplaints
        AS DECIMAL(5,2)
    );
END;
GO

-- Admin dashboard stored procedure

CREATE OR ALTER PROCEDURE dbo.usp_GetAdminDashboardSummary
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        -- Overall statistics
        (SELECT COUNT(*) FROM dbo.Users) AS TotalUsers,
        (SELECT COUNT(*) FROM dbo.Clients) AS TotalClients,
        (SELECT COUNT(*) FROM dbo.Freelancers) AS TotalFreelancers,
        (SELECT COUNT(*) FROM dbo.Projects) AS TotalProjects,
        (SELECT COUNT(*) FROM dbo.Proposals) AS TotalProposals,
        (SELECT COUNT(*) FROM dbo.Assignments) AS TotalAssignments,
        (SELECT COUNT(*) FROM dbo.Payments) AS TotalPayments,
        (SELECT COUNT(*) FROM dbo.Reviews) AS TotalReviews,
        (SELECT COUNT(*) FROM dbo.Complaints) AS TotalComplaints,

        -- Status-based statistics
        (SELECT COUNT(*) FROM dbo.Users
         WHERE AccountStatus = 'Active') AS ActiveUsers,

        (SELECT COUNT(*) FROM dbo.Projects
         WHERE ProjectStatus = 'Open') AS OpenProjects,

        (SELECT COUNT(*) FROM dbo.Proposals
         WHERE ProposalStatus = 'Pending') AS PendingProposals,

        (SELECT COUNT(*) FROM dbo.Assignments
         WHERE AssignmentStatus = 'Pending') AS PendingAssignments,

        (SELECT COUNT(*) FROM dbo.Payments
         WHERE PaymentStatus = 'Completed') AS CompletedPayments,

        (SELECT COUNT(*) FROM dbo.Complaints
         WHERE ComplaintStatus = 'Pending') AS PendingComplaints,

        -- Financial analytics
        (SELECT ISNULL(SUM(Amount), 0)
         FROM dbo.Payments
         WHERE PaymentStatus = 'Completed')
         AS TotalCompletedPaymentAmount,

        (SELECT ISNULL(SUM(Amount), 0)
         FROM dbo.Payments
         WHERE PaymentStatus = 'Pending')
         AS TotalPendingPaymentAmount,

        -- Review analytics
        (SELECT CAST(
            ISNULL(AVG(CAST(Rating AS DECIMAL(10,2))), 0)
            AS DECIMAL(4,2))
         FROM dbo.Reviews) AS AverageReviewRating,

        -- Complaint analytics
        dbo.fn_GetComplaintResolutionRate()
            AS ComplaintResolutionRate;

END;
GO
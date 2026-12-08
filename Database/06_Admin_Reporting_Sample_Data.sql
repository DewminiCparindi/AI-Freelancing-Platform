USE AIFreelanceDB;
GO
-- Member 6: Admin, Reporting and Analytics
-- Requires Member 4's ten completed sample assignments.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Assignments TABLE (
        RowNo int PRIMARY KEY,
        AssignmentID int UNIQUE NOT NULL,
        ClientUserID int NOT NULL,
        FreelancerUserID int NOT NULL
    );

    INSERT INTO @Assignments (RowNo, AssignmentID, ClientUserID, FreelancerUserID)
    SELECT ROW_NUMBER() OVER (ORDER BY a.AssignmentID),
           a.AssignmentID, c.UserID, f.UserID
    FROM dbo.Assignments AS a
    JOIN dbo.Proposals AS p ON p.ProposalID = a.ProposalID
    JOIN dbo.Projects AS pr ON pr.ProjectID = p.ProjectID
    JOIN dbo.Clients AS c ON c.ClientID = pr.ClientID
    JOIN dbo.Freelancers AS f ON f.FreelancerID = p.FreelancerID
    WHERE p.ProposalDescription LIKE 'M4 review sample proposal:%'
      AND a.AssignmentStatus = 'Completed';

    IF (SELECT COUNT(*) FROM @Assignments) <> 10
        THROW 50001, 'Expected exactly 10 completed Member 4 sample assignments. Run or check Member 4 sample data first.', 1;

    DECLARE @Samples TABLE (
        RowNo int PRIMARY KEY,
        Reporter varchar(10) NOT NULL,
        Description varchar(1000) NOT NULL,
        ComplaintStatus varchar(20) NOT NULL
    );

    INSERT INTO @Samples VALUES
    (1, 'Client', 'M6 complaint sample 01: Final deliverables arrived after the agreed deadline, delaying the client review.', 'Pending'),
    (2, 'Freelancer', 'M6 complaint sample 02: Freelancer has requested clarification regarding the payment confirmation details after delivery.', 'Pending'),
    (3, 'Client', 'M6 complaint sample 03: Delivered service lacks the agreed usage instructions.', 'Pending'),
    (4, 'Client', 'M6 complaint sample 04: Progress updates were inconsistent and clarification requests went unanswered.', 'Under Review'),
    (5, 'Freelancer', 'M6 complaint sample 05: Client requested additional revisions beyond the agreed scope without discussing compensation.', 'Under Review'),
    (6, 'Client', 'M6 complaint sample 06: Several agreed acceptance criteria were not met in the final delivery.', 'Under Review'),
    (7, 'Freelancer', 'M6 complaint sample 07: Payment confirmation was delayed; the client subsequently confirmed settlement.', 'Resolved'),
    (8, 'Client', 'M6 complaint sample 08: Missing documentation was supplied after the complaint was raised.', 'Resolved'),
    (9, 'Client', 'M6 complaint sample 09: Quality issues in the delivered work were corrected and accepted.', 'Resolved'),
    (10, 'Freelancer', 'M6 complaint sample 10: Conflicting client instructions were clarified and the agreed scope was confirmed.', 'Resolved');

    DECLARE @Expected TABLE (
        AssignmentID int NOT NULL,
        UserID int NOT NULL,
        Description varchar(1000) NOT NULL,
        ComplaintStatus varchar(20) NOT NULL
    );
    INSERT INTO @Expected
    SELECT a.AssignmentID,
           CASE WHEN s.Reporter = 'Client' THEN a.ClientUserID ELSE a.FreelancerUserID END,
           s.Description, s.ComplaintStatus
    FROM @Assignments AS a JOIN @Samples AS s ON s.RowNo = a.RowNo;

    INSERT INTO dbo.Complaints (UserID, AssignmentID, Description, ComplaintDate, ComplaintStatus)
    SELECT e.UserID, e.AssignmentID, e.Description, GETDATE(), e.ComplaintStatus
    FROM @Expected AS e
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Complaints AS x WITH (UPDLOCK, HOLDLOCK)
        WHERE x.AssignmentID = e.AssignmentID AND x.UserID = e.UserID
          AND x.Description = e.Description
    );
    DECLARE @Inserted int = @@ROWCOUNT;

    -- Reject duplicate or inconsistent sample identities; preserve existing complaint statuses.
    IF EXISTS (
        SELECT e.Description FROM @Expected AS e
        LEFT JOIN dbo.Complaints AS x ON x.Description = e.Description
        GROUP BY e.Description
        HAVING COUNT(x.ComplaintID) <> 1
           OR SUM(CASE WHEN x.AssignmentID = e.AssignmentID AND x.UserID = e.UserID THEN 1 ELSE 0 END) <> 1
    )
        THROW 50002, 'Sample complaint identity mismatch or duplicate detected.', 1;

    COMMIT TRANSACTION;

    -- Verification: only the ten Member 6 sample complaints.
    SELECT @Inserted AS InsertedRecords;
    SELECT x.ComplaintID, x.AssignmentID, x.UserID, x.Description,
           x.ComplaintDate, x.ComplaintStatus
    FROM dbo.Complaints AS x JOIN @Expected AS e
      ON x.AssignmentID = e.AssignmentID AND x.UserID = e.UserID AND x.Description = e.Description
    ORDER BY x.Description;

    SELECT x.ComplaintStatus, COUNT(*) AS Total
    FROM dbo.Complaints AS x JOIN @Expected AS e
      ON x.AssignmentID = e.AssignmentID AND x.UserID = e.UserID AND x.Description = e.Description
    GROUP BY x.ComplaintStatus ORDER BY x.ComplaintStatus;

    SELECT COUNT(*) AS TotalSampleComplaints,
           CAST(100.0 * SUM(CASE WHEN x.ComplaintStatus = 'Resolved' THEN 1 ELSE 0 END)
                / NULLIF(COUNT(*), 0) AS decimal(5,2)) AS SampleResolutionRate
    FROM dbo.Complaints AS x JOIN @Expected AS e
      ON x.AssignmentID = e.AssignmentID AND x.UserID = e.UserID AND x.Description = e.Description;

    -- Overall database rate may differ if other complaints exist.
    SELECT COUNT(*) AS TotalComplaints,
           CAST(COALESCE(100.0 * SUM(CASE WHEN ComplaintStatus = 'Resolved' THEN 1 ELSE 0 END)
                / NULLIF(COUNT(*), 0), 0) AS decimal(5,2)) AS OverallResolutionRate
    FROM dbo.Complaints;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

USE AIFreelanceDB;
GO


USE AIFreelanceDB;
GO

-- Insert 10 sample projects

INSERT INTO dbo.Projects
    (ClientID, Title, Description, Budget, PostedDate, Deadline, ProjectStatus)
SELECT
    1,
    S.Title,
    S.Description,
    S.Budget,
    CAST(GETDATE() AS date),
    DATEADD(DAY, 30, CAST(GETDATE() AS date)),
    'Open'
FROM
(
    VALUES
    ('M4 Sample Project 01', 'Website development project', 50000),
    ('M4 Sample Project 02', 'Mobile application development', 75000),
    ('M4 Sample Project 03', 'Database management system', 40000),
    ('M4 Sample Project 04', 'E commerce website development', 90000),
    ('M4 Sample Project 05', 'AI chatbot development', 65000),
    ('M4 Sample Project 06', 'Graphic design project', 30000),
    ('M4 Sample Project 07', 'Business management system', 80000),
    ('M4 Sample Project 08', 'Portfolio website development', 25000),
    ('M4 Sample Project 09', 'Machine learning project', 100000),
    ('M4 Sample Project 10', 'Online booking system', 55000)
) AS S(Title, Description, Budget)
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Projects P
    WHERE P.Title = S.Title
);
GO

-- Insert 10 sample proposals

INSERT INTO dbo.Proposals
    (ProjectID, FreelancerID, ProposedAmount,
     ProposalDescription, ProposalStatus)
SELECT
    P.ProjectID,
    1,
    P.Budget,
    'Sample proposal submitted by Freelancer 1.',
    'Accepted'
FROM dbo.Projects P
WHERE P.Title LIKE 'M4 Sample Project%'
AND NOT EXISTS
(
    SELECT 1
    FROM dbo.Proposals PR
    WHERE PR.ProjectID = P.ProjectID
      AND PR.FreelancerID = 1
      AND PR.ProposalDescription =
          'Sample proposal submitted by Freelancer 1.'
);
GO

-- Insert 10 sample assignments

INSERT INTO dbo.Assignments
    (ProposalID, AgreedAmount, StartDate, EndDate, AssignmentStatus)
SELECT
    PR.ProposalID,
    PR.ProposedAmount,
    CAST(GETDATE() AS date),
    DATEADD(DAY, 30, CAST(GETDATE() AS date)),
    'Pending'
FROM dbo.Proposals PR
INNER JOIN dbo.Projects P
    ON PR.ProjectID = P.ProjectID
WHERE P.Title LIKE 'M4 Sample Project%'
  AND PR.ProposalStatus = 'Accepted'
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.Assignments A
      WHERE A.ProposalID = PR.ProposalID
  );
GO
-- View existing sample data

SELECT * FROM dbo.Clients;

SELECT * FROM dbo.Freelancers;

SELECT * FROM dbo.Projects;

SELECT * FROM dbo.Proposals;

SELECT * FROM dbo.Assignments;
GO

-- Count existing records

SELECT 'Clients' AS TableName, COUNT(*) AS TotalRecords
FROM dbo.Clients

UNION ALL

SELECT 'Freelancers', COUNT(*)
FROM dbo.Freelancers

UNION ALL

SELECT 'Projects', COUNT(*)
FROM dbo.Projects

UNION ALL

SELECT 'Proposals', COUNT(*)
FROM dbo.Proposals

UNION ALL

SELECT 'Assignments', COUNT(*)
FROM dbo.Assignments;
GO
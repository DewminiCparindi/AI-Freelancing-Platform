USE AIFreelanceDB;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Serialize concurrent executions of this seed script.
    DECLARE @LockResult INT;
    EXEC @LockResult = sys.sp_getapplock
        @Resource = N'AIFreelanceDB.Member3.SampleData',
        @LockMode = 'Exclusive',
        @LockOwner = 'Transaction',
        @LockTimeout = 15000;
    IF @LockResult < 0
        THROW 51000, 'Could not acquire sample-data lock. Retry later.', 1;

    DECLARE @Seed TABLE
    (
        ClientEmail VARCHAR(255) NOT NULL PRIMARY KEY,
        Title VARCHAR(255) NOT NULL,
        Description VARCHAR(1000) NOT NULL,
        Budget DECIMAL(12,2) NOT NULL,
        DaysToDeadline INT NOT NULL,
        SkillName VARCHAR(100) NOT NULL,
        RequirementDescription VARCHAR(255) NOT NULL
    );

    INSERT INTO @Seed
        (ClientEmail, Title, Description, Budget, DaysToDeadline,
         SkillName, RequirementDescription)
    VALUES
    ('Nimal.client@example.com',
     'BrightPath AI Customer Support Chatbot',
     'Build a customer support chatbot for BrightPath Technologies using approved product FAQs, conversation history and human-agent escalation. Deliver an API, a web chat interface and a test report.',
     85000.00, 45, 'AI Chatbot Development',
     'Implement FAQ retrieval, conversation context and escalation; evaluate answer relevance using at least 50 representative customer questions.'),
    ('Ayesha.client@example.com',
     'Digital Solutions AI Ticket Classification',
     'Develop a model that classifies incoming support tickets by topic and urgency for Digital Solutions Lanka. Provide a labelled dataset split, evaluation metrics and an inference API.',
     65000.00, 35, 'Machine Learning',
     'Train and compare ticket classifiers; report macro F1, confusion matrices and performance on a held-out test set.'),
    ('Kavindu.client@example.com',
     'Vertex AI Equipment Anomaly Detection',
     'Create an anomaly detection prototype for equipment sensor readings at Vertex Innovations. Detect unusual operating patterns and present alerts for engineer review.',
     110000.00, 60, 'Deep Learning',
     'Develop a time-series anomaly model, document preprocessing and thresholds, and evaluate false alarms on held-out sensor data.'),
    ('Tharushi.client@example.com',
     'Northstar Healthcare Appointment Demand Forecast',
     'Forecast weekly appointment demand for Northstar Healthcare using de-identified aggregate booking data. Provide forecasts and uncertainty estimates to support staffing decisions.',
     90000.00, 45, 'Data Science',
     'Prepare aggregate booking features, compare forecasting models with time-based validation and report MAE with forecast uncertainty.'),
    ('Dilan.client@example.com',
     'Ceylon Learning AI Practice Question Generator',
     'Build a tool that generates practice questions and answer explanations from approved learning materials for Ceylon Learning Labs. Include teacher review before questions are published.',
     75000.00, 40, 'Generative AI',
     'Generate source-grounded questions and explanations, include source references and a teacher approval step, and evaluate factual accuracy.'),
    ('Amaya.client@example.com',
     'GreenLeaf Retail AI Sales Forecasting',
     'Develop a product-level sales forecasting dashboard for GreenLeaf Retail to support stock planning. Compare an AI forecasting approach with a seasonal baseline.',
     80000.00, 45, 'Data Analytics',
     'Analyse seasonality and missing sales data; compare forecast errors against a baseline and display stock-planning insights.'),
    ('Imasha.client@example.com',
     'Apex Finance AI Transaction Anomaly Review',
     'Develop a prototype that flags unusual transactions for manual review at Apex Finance Group using synthetic or anonymised data. Provide interpretable scores without automatically blocking transactions.',
     125000.00, 60, 'Machine Learning',
     'Build an anomaly scoring pipeline, explain flagged features and report precision and recall on a labelled evaluation sample.'),
    ('Vihas.client@example.com',
     'OceanView Logistics Delivery Model Deployment',
     'Deploy a delivery-delay prediction model for OceanView Logistics. Package the model as a versioned service with repeatable deployment, logging and monitoring for prediction drift.',
     100000.00, 50, 'MLOps',
     'Create a reproducible model-serving pipeline with version tracking, automated validation, health checks and drift-monitoring metrics.'),
    ('Vihanga.client@example.com',
     'Nova Media AI Campaign Content Assistant',
     'Create an AI writing assistant for Nova Media Works that drafts campaign copy from approved brand guidelines. Include tone controls, output review and checks for unsupported claims.',
     60000.00, 30, 'Prompt Engineering',
     'Design and evaluate reusable prompt templates for brand tone, factual grounding and consistent structured output with human approval.'),
    ('Isindu.client@example.com',
     'Summit Manufacturing Visual Defect Detection',
     'Build an image-based quality inspection prototype for Summit Manufacturing. Detect visible product defects and provide annotated predictions for quality inspectors.',
     130000.00, 60, 'Computer Vision',
     'Train and evaluate a defect detection model on labelled product images; report precision, recall and example annotated predictions.');

    -- Report missing/inactive clients before any project insertion.
    IF EXISTS
    (
        SELECT 1 FROM @Seed s
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.Users u
            JOIN dbo.Clients c ON c.UserID = u.UserID
            JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE u.Email = s.ClientEmail
              AND r.RoleName = 'Client' AND u.AccountStatus = 'Active'
        )
    )
    BEGIN
        SELECT s.ClientEmail AS MissingOrInactiveSampleClient
        FROM @Seed s
        WHERE NOT EXISTS
        (
            SELECT 1 FROM dbo.Users u
            JOIN dbo.Clients c ON c.UserID = u.UserID
            JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE u.Email = s.ClientEmail
              AND r.RoleName = 'Client' AND u.AccountStatus = 'Active'
        );
        THROW 51001, 'Run Member 2 client sample data first; all ten sample clients must exist and be active Clients.', 1;
    END;

    IF EXISTS
    (
        SELECT 1 FROM @Seed s
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Skills k WHERE k.SkillName = s.SkillName)
    )
    BEGIN
        SELECT DISTINCT s.SkillName AS MissingSkill
        FROM @Seed s
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Skills k WHERE k.SkillName = s.SkillName);
        THROW 51002, 'Required skills are missing. Run Member 1 skills seed before this script.', 1;
    END;

    DECLARE @Resolved TABLE
    (
        ClientEmail VARCHAR(255) PRIMARY KEY,
        ClientID INT NOT NULL,
        Title VARCHAR(255) NOT NULL,
        SkillID INT NOT NULL,
        ProjectID INT NULL
    );
    INSERT INTO @Resolved (ClientEmail, ClientID, Title, SkillID)
    SELECT s.ClientEmail, c.ClientID, s.Title, k.SkillID
    FROM @Seed s
    JOIN dbo.Users u ON u.Email = s.ClientEmail
    JOIN dbo.Clients c ON c.UserID = u.UserID
    JOIN dbo.Roles r ON r.RoleID = u.RoleID AND r.RoleName = 'Client'
    JOIN dbo.Skills k ON k.SkillName = s.SkillName
    WHERE u.AccountStatus = 'Active';

    -- Never silently choose between pre-existing duplicate project matches.
    IF EXISTS
    (
        SELECT r.ClientEmail FROM @Resolved r
        JOIN dbo.Projects p WITH (UPDLOCK, HOLDLOCK)
          ON p.ClientID = r.ClientID AND p.Title = r.Title
        GROUP BY r.ClientEmail HAVING COUNT(*) > 1
    )
        THROW 51003, 'Duplicate client/title project matches already exist. Resolve them before rerunning; no records were changed.', 1;

    DECLARE @Today DATE = CONVERT(DATE, GETDATE());
    DECLARE @ProjectsInserted INT, @RequirementsInserted INT;

    INSERT INTO dbo.Projects
        (ClientID, Title, Description, Budget, PostedDate, Deadline, ProjectStatus)
    SELECT r.ClientID, s.Title, s.Description, s.Budget,
           DATEADD(DAY, -60, @Today), DATEADD(DAY, s.DaysToDeadline - 60, @Today), 'Open'
    FROM @Seed s
    JOIN @Resolved r ON r.ClientEmail = s.ClientEmail
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.Projects p WITH (UPDLOCK, HOLDLOCK)
        WHERE p.ClientID = r.ClientID AND p.Title = s.Title
    );
    SET @ProjectsInserted = @@ROWCOUNT;

    UPDATE r SET ProjectID = p.ProjectID
    FROM @Resolved r
    JOIN dbo.Projects p ON p.ClientID = r.ClientID AND p.Title = r.Title;

    IF (SELECT COUNT(*) FROM @Resolved WHERE ProjectID IS NOT NULL) <> 10
        THROW 51004, 'Expected exactly ten resolved sample projects. All changes rolled back.', 1;

    INSERT INTO dbo.Project_Requirements (ProjectID, SkillID, Description)
    SELECT r.ProjectID, r.SkillID, s.RequirementDescription
    FROM @Resolved r
    JOIN @Seed s ON s.ClientEmail = r.ClientEmail
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.Project_Requirements pr WITH (UPDLOCK, HOLDLOCK)
        WHERE pr.ProjectID = r.ProjectID AND pr.SkillID = r.SkillID
    );
    SET @RequirementsInserted = @@ROWCOUNT;

    IF EXISTS
    (
        SELECT r.ProjectID FROM @Resolved r
        LEFT JOIN dbo.Project_Requirements pr
          ON pr.ProjectID = r.ProjectID AND pr.SkillID = r.SkillID
        GROUP BY r.ProjectID HAVING COUNT(pr.RequirementID) <> 1
    )
        THROW 51005, 'Each sample project must have exactly one matching seeded skill requirement. Check existing duplicates.', 1;

    COMMIT TRANSACTION;

    SELECT @ProjectsInserted AS ProjectsInsertedThisRun,
           @RequirementsInserted AS RequirementsInsertedThisRun,
           (SELECT COUNT(*) FROM @Resolved) AS SampleProjectsResolved;

    -- Integration mapping: share this result with Members 4, 5 and 6.
    SELECT r.ClientEmail, r.ClientID, r.Title, r.ProjectID,
           s.SkillName, r.SkillID, pr.RequirementID,
           p.ProjectStatus, p.Budget, p.PostedDate, p.Deadline
    FROM @Resolved r
    JOIN @Seed s ON s.ClientEmail = r.ClientEmail
    JOIN dbo.Projects p ON p.ProjectID = r.ProjectID
    JOIN dbo.Project_Requirements pr
      ON pr.ProjectID = r.ProjectID AND pr.SkillID = r.SkillID
    ORDER BY r.ClientEmail;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO



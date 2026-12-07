USE AIFreelanceDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY

    BEGIN TRANSACTION;

    DECLARE @FreelancerRoleID INT;

    SELECT @FreelancerRoleID = RoleID
    FROM dbo.Roles
    WHERE RoleName = 'Freelancer';

    IF @FreelancerRoleID IS NULL
    BEGIN
        THROW 50001, 'Freelancer role does not exist.', 1;
    END;

    INSERT INTO dbo.Skills
    (
        SkillName,
        Description
    )

    SELECT
        S.SkillName,
        S.Description

    FROM
    (
        VALUES

        ('Machine Learning',
         'Development of machine learning models'),

        ('Deep Learning',
         'Neural networks and deep learning models'),

        ('Natural Language Processing',
         'Processing and understanding human language'),

        ('Computer Vision',
         'Image and video analysis'),

        ('Generative AI',
         'Development of generative AI applications'),

        ('Data Analytics',
         'Analysis and interpretation of data'),

        ('Data Science',
         'Statistical analysis and predictive modelling'),

        ('AI Chatbot Development',
         'Development of intelligent chatbots'),

        ('Prompt Engineering',
         'Designing effective AI prompts'),

        ('MLOps',
         'Deployment and management of machine learning models')

    ) AS S(SkillName, Description)

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Skills Existing
        WHERE Existing.SkillName = S.SkillName
    );

    DECLARE @FreelancerSeed TABLE
    (
        FullName VARCHAR(100),
        Email VARCHAR(255),
        Biography VARCHAR(500),
        HourlyRate DECIMAL(10,2),
        ExperienceYears INT,
        PasswordHash VARCHAR(255)
    );

    INSERT INTO @FreelancerSeed
    VALUES

    (
        'Dinel Perera',
        'Dinelfreelancer@example.com',
        'Experienced machine learning developer specialising in predictive models.',
        35.00,
        5,
        'AQAAAAIAAYagAAAAEA1QFoZSN8pDV2qloISEsS6CyWd53FGuklBCnF4Q9aTwZKDqy4sN5rVwNWBcFWdJeg=='
    ),

    (
        'Sarah Fernando',
        'Sarahfreelancer@example.com',
        'AI chatbot developer with expertise in natural language processing.',
        40.00,
        4,
        'AQAAAAIAAYagAAAAEN39zxzyA2rRnJyTnxU4BLHv1jfB0koBH+JHo2IvLNyb2b0j00mpjG27HsF2UYwLeA=='
    ),

    (
        'Michel Alwis',
        'Michelfreelancer@example.com',
        'Computer vision specialist experienced in image recognition solutions.',
        45.00,
        6,
        'AQAAAAIAAYagAAAAEEHpXhD6P7Jay9HSV2ZHRlcn/p/4Xzxd8Ot7CvkEU8/6P0Ru+QEOEWko4tz587ifFA=='
    ),

    (
        'Esala Kumara',
        'Esalafreelancer@example.com',
        'Generative AI developer focused on prompt engineering and AI applications.',
        38.00,
        3,
        'AQAAAAIAAYagAAAAEMPP0459gi2P8JZ0sjtw6AXIPJsmWU48ATUAEf7YrH8s2UE0Wx0JlV/PBv2cBQcbwA=='
    ),

    (
        'Janith Kavinga',
        'Janithfreelancer@example.com',
        'Data scientist specialising in analytics and statistical modelling.',
        42.00,
        7,
        'AQAAAAIAAYagAAAAEJlTF+nXjjdFv4QwjwWKGDXwYGi7sgFgsyLMFbyMyMYhjnkq1mI6UEF56FBiMSCyAQ=='
    ),

    (
        'Onali Vihanga',
        'Onalifreelancer@example.com',
        'Machine learning engineer with experience in deploying AI models.',
        50.00,
        8,
        'AQAAAAIAAYagAAAAEPTveTeyzziV8mvD2tF+5mANesbnBoPhrRJft/aZx6ahhJG0LkR9FjfZFAzk2vNVwg=='
    ),

    (
        'Wasantha Kumara',
        'Wasanthafreelancer@example.com',
        'AI developer working on computer vision and intelligent analytics.',
        32.00,
        2,
        'AQAAAAIAAYagAAAAENtVTeXfe3NLDMdoL55bZUlvUCU/K4/uu9CBpxPwGkhiKXg02cwR35pQfxzdX/8KYw=='
    ),

    (
        'Sahan Perera',
        'Sahanfreelancer@example.com',
        'Professional chatbot developer and natural language processing specialist.',
        48.00,
        5,
        'AQAAAAIAAYagAAAAEJi6RpftNFtTeEv1qNQ8ODlgVWM1aT7KztTXYaEsv2gLQQUH36s4wDMLNQ205XlgpA=='
    ),

    (
        'Charith Fernando',
        'Charithfreelancer@example.com',
        'MLOps engineer experienced in deploying and managing machine learning systems.',
        55.00,
        9,
        'AQAAAAIAAYagAAAAEDrHEn3IQrVBmjd5d5NpFWz7nrAnZSetVPXkze02nmZnyGX4Tm74pp/qJCZy82cS9w=='
    ),

    (
        'Ihas Perera',
        'Ihasfreelancer@example.com',
        'AI specialist with expertise in generative AI and prompt engineering.',
        37.00,
        3,
        'AQAAAAIAAYagAAAAEF/RmUYbqfLoDy4aWddX1WryVwVZdZdAHy9MpsbUBEdu3oLSxZWb6DFEUdAttMWNLA=='
    );

    IF EXISTS
    (
        SELECT 1
        FROM @FreelancerSeed S
        INNER JOIN dbo.Users U
            ON U.Email = S.Email
        WHERE U.RoleID <> @FreelancerRoleID
    )
    BEGIN
        THROW 50002,
        'A sample email already belongs to another user role.',
        1;
    END;

    INSERT INTO dbo.Users
    (
        RoleID,
        FullName,
        Email,
        PasswordHash,
        AccountStatus
    )

    SELECT
        @FreelancerRoleID,
        S.FullName,
        S.Email,
        S.PasswordHash,
        'Active'

    FROM @FreelancerSeed S

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Users U
        WHERE U.Email = S.Email
    );

    INSERT INTO dbo.Freelancers
    (
        UserID,
        Biography,
        HourlyRate,
        ExperienceYears
    )

    SELECT
        U.UserID,
        S.Biography,
        S.HourlyRate,
        S.ExperienceYears

    FROM @FreelancerSeed S

    INNER JOIN dbo.Users U
        ON U.Email = S.Email
        AND U.RoleID = @FreelancerRoleID

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Freelancers F
        WHERE F.UserID = U.UserID
    );

    DECLARE @FreelancerSkillSeed TABLE
    (
        Email VARCHAR(255),
        SkillName VARCHAR(100),
        ProficiencyLevel VARCHAR(50)
    );

    INSERT INTO @FreelancerSkillSeed
    VALUES

    ('Dinelfreelancer@example.com', 'Machine Learning', 'Advanced'),
    ('Dinelfreelancer@example.com', 'Deep Learning', 'Advanced'),
    ('Dinelfreelancer@example.com', 'Data Science', 'Intermediate'),

    ('Sarahfreelancer@example.com', 'Natural Language Processing', 'Expert'),
    ('Sarahfreelancer@example.com', 'AI Chatbot Development', 'Advanced'),
    ('Sarahfreelancer@example.com', 'Prompt Engineering', 'Advanced'),

    ('Michelfreelancer@example.com', 'Computer Vision', 'Advanced'),
    ('Michelfreelancer@example.com', 'Deep Learning', 'Intermediate'),
    ('Michelfreelancer@example.com', 'Machine Learning', 'Intermediate'),

    ('Esalafreelancer@example.com', 'Generative AI', 'Expert'),
    ('Esalafreelancer@example.com', 'Prompt Engineering', 'Expert'),
    ('Esalafreelancer@example.com', 'AI Chatbot Development', 'Advanced'),

    ('Janithfreelancer@example.com', 'Data Analytics', 'Expert'),
    ('Janithfreelancer@example.com', 'Data Science', 'Advanced'),
    ('Janithfreelancer@example.com', 'Machine Learning', 'Intermediate'),

    ('Onalifreelancer@example.com', 'MLOps', 'Advanced'),
    ('Onalifreelancer@example.com', 'Machine Learning', 'Advanced'),
    ('Onalifreelancer@example.com', 'Deep Learning', 'Intermediate'),

    ('Wasanthafreelancer@example.com', 'Computer Vision', 'Expert'),
    ('Wasanthafreelancer@example.com', 'Data Science', 'Advanced'),
    ('Wasanthafreelancer@example.com', 'Data Analytics', 'Advanced'),

    ('Sahanfreelancer@example.com', 'AI Chatbot Development', 'Expert'),
    ('Sahanfreelancer@example.com', 'Natural Language Processing', 'Advanced'),
    ('Sahanfreelancer@example.com', 'Generative AI', 'Intermediate'),

    ('Charithfreelancer@example.com', 'MLOps', 'Expert'),
    ('Charithfreelancer@example.com', 'Data Analytics', 'Advanced'),
    ('Charithfreelancer@example.com', 'Machine Learning', 'Advanced'),

    ('Ihasfreelancer@example.com', 'Prompt Engineering', 'Expert'),
    ('Ihasfreelancer@example.com', 'Natural Language Processing', 'Advanced'),
    ('Ihasfreelancer@example.com', 'Generative AI', 'Expert');

    INSERT INTO dbo.Freelancer_Skills
    (
        FreelancerID,
        SkillID,
        ProficiencyLevel
    )

    SELECT
        F.FreelancerID,
        S.SkillID,
        FS.ProficiencyLevel

    FROM @FreelancerSkillSeed FS

    INNER JOIN dbo.Users U
        ON U.Email = FS.Email
        AND U.RoleID = @FreelancerRoleID

    INNER JOIN dbo.Freelancers F
        ON F.UserID = U.UserID

    INNER JOIN dbo.Skills S
        ON S.SkillName = FS.SkillName

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Freelancer_Skills Existing
        WHERE Existing.FreelancerID = F.FreelancerID
          AND Existing.SkillID = S.SkillID
    );

    COMMIT TRANSACTION;

    PRINT 'Freelancer sample data inserted successfully.';
    PRINT 'Freelancer profiles created successfully.';
    PRINT 'Freelancer skills assigned successfully.';

END TRY

BEGIN CATCH

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;

GO

SELECT
    U.UserID,
    U.FullName,
    U.Email,
    U.AccountStatus,
    F.FreelancerID,
    F.HourlyRate,
    F.ExperienceYears

FROM dbo.Users U

INNER JOIN dbo.Freelancers F
    ON U.UserID = F.UserID

INNER JOIN dbo.Roles R
    ON U.RoleID = R.RoleID

WHERE R.RoleName = 'Freelancer'

ORDER BY F.FreelancerID;

SELECT
    SkillID,
    SkillName,
    Description

FROM dbo.Skills

ORDER BY SkillID;

SELECT
    U.FullName,
    S.SkillName,
    FS.ProficiencyLevel

FROM dbo.Freelancer_Skills FS

INNER JOIN dbo.Freelancers F
    ON FS.FreelancerID = F.FreelancerID

INNER JOIN dbo.Users U
    ON F.UserID = U.UserID

INNER JOIN dbo.Skills S
    ON FS.SkillID = S.SkillID

ORDER BY U.FullName, S.SkillName;

SELECT
    'Freelancer Users' AS TableName,
    COUNT(*) AS TotalRecords

FROM dbo.Users U

INNER JOIN dbo.Roles R
    ON U.RoleID = R.RoleID

WHERE R.RoleName = 'Freelancer'

UNION ALL

SELECT
    'Freelancers',
    COUNT(*)

FROM dbo.Freelancers

UNION ALL

SELECT
    'Skills',
    COUNT(*)

FROM dbo.Skills

UNION ALL

SELECT
    'Freelancer Skills',
    COUNT(*)

FROM dbo.Freelancer_Skills;

GO

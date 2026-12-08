USE AIFreelanceDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY

    BEGIN TRANSACTION;

    
    
    

    DECLARE @ClientRoleID INT;

    SELECT @ClientRoleID = RoleID
    FROM dbo.Roles
    WHERE RoleName = 'Client';

    IF @ClientRoleID IS NULL
    BEGIN
        THROW 50001, 'Client role does not exist.', 1;
    END;


    
    
    

    DECLARE @ClientSeed TABLE
    (
        FullName VARCHAR(100),
        Email VARCHAR(255),
        OrganizationName VARCHAR(100),
        ContactNumber VARCHAR(20),
        PasswordHash VARCHAR(255)
    );

    INSERT INTO @ClientSeed
    VALUES

    (
        'Nimal Perera',
        'Nimal.client@example.com',
        'BrightPath Technologies',
        '0771234561',
        'AQAAAAIAAYagAAAAEPUR1zTKrMsM6TJVEwc1AHahbr+gj8r+j6YTVTbch1jeJdWNJ14LQhuqhbAPNUE4+w=='
    ),

    (
        'Ayesha Fernando',
        'Ayesha.client@example.com',
        'Digital Solutions Lanka',
        '0721234562',
        'AQAAAAIAAYagAAAAEBkg/6GcJi6aBdSbG7AZMNpZfP6fzLt5HsZCchrI4zOCW+AWePLojtGM6Hh5anp+aA=='
    ),

    (
        'Kavindu Silva',
        'Kavindu.client@example.com',
        'Vertex Innovations',
        '0722225541',
        'AQAAAAIAAYagAAAAEMMcaesChZgqCy2CLquMt4wYKwNEtqtEgEJQoIeH+urup2b2rkE0cPt2zLEjDFSmcw=='
    ),

    (
        'Tharushi Jayawardena',
        'Tharushi.client@example.com',
        'Northstar Healthcare',
        '0768189584',
        'AQAAAAIAAYagAAAAEFtZLRsiu0C/D89fUQd2UVMN567RUrNgTikepBJX2rERk0VsIVv6t2wVDWFM9oBjDg=='
    ),

    (
        'Dilan Wijesinghe',
        'Dilan.client@example.com',
        'Ceylon Learning Labs',
        '0729006915',
        'AQAAAAIAAYagAAAAEF1XmXznmJ1DcUXsXi5tS4S+KFD4e1//j/fsVMC6DhC5vUTDDSy2ap/iDIzgb/51kw=='
    ),

    (
        'Amaya Fernando',
        'Amaya.client@example.com',
        'GreenLeaf Retail',
        '0725896630',
        'AQAAAAIAAYagAAAAEMsM+LT8mxonl18pcrWLyLvHKy1bz10MdpncBMML0enjX5/8pAU11dOROJz2iotJMQ=='
    ),

    (
        'Imasha Ruwan',
        'Imasha.client@example.com',
        'Apex Finance Group',
        '0748595521',
        'AQAAAAIAAYagAAAAEGm4XkeaxjIlYjO2N00pICi5NLbYmx3eeXdQQYU81ktE4pBVZfMGKYdyVxybNdEjaA=='
    ),

    (
        'Vihas Silva',
        'Vihas.client@example.com',
        'OceanView Logistics',
        '0758892100',
        'AQAAAAIAAYagAAAAEBXZAmedB/c0SNugV/XW2u3jIVgu0V2T1Q2HvO03pom3O68fTK5gbaQKu5/ksTIu5g=='
    ),

    (
        'Vihanga Wijesuriya',
        'Vihanga.client@example.com',
        'Nova Media Works',
        '0741258989',
        'AQAAAAIAAYagAAAAELxNw3/E3zHTH0zsVRvT17InR8LPgwHSxSTDNS7jkjhOxjdkiGL3JzgrBUcVFoR/vQ=='
    ),

    (
        'Isindu Kumara',
        'Isindu.client@example.com',
        'Summit Manufacturing',
        '0771234570',
        'AQAAAAIAAYagAAAAEJkm6uKIZHggukgalsKZQ/iPVcxgn2XKC1SgPnD44hbCbTFcpwH6c1hO58I5AKccEw=='
    );
   

    IF EXISTS
    (
        SELECT 1
        FROM @ClientSeed S
        INNER JOIN dbo.Users U
            ON U.Email = S.Email
        WHERE U.RoleID <> @ClientRoleID
    )
    BEGIN
        THROW 50002,
        'A sample email belongs to another role.',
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
        @ClientRoleID,
        S.FullName,
        S.Email,
        S.PasswordHash,
        'Active'

    FROM @ClientSeed S

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Users U
        WHERE U.Email = S.Email
    );


    
    
    

    INSERT INTO dbo.Clients
    (
        UserID,
        OrganizationName,
        ContactNumber
    )

    SELECT
        U.UserID,
        S.OrganizationName,
        S.ContactNumber

    FROM @ClientSeed S

    INNER JOIN dbo.Users U
        ON U.Email = S.Email
        AND U.RoleID = @ClientRoleID

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Clients C
        WHERE C.UserID = U.UserID
    );


    
    
    

    INSERT INTO dbo.AI_Services
    (
        ServiceName,
        Description
    )

    SELECT
        S.ServiceName,
        S.Description

    FROM
    (
        VALUES

        (
            'AI Chatbot Development',
            'Development of intelligent AI-powered chatbots.'
        ),

        (
            'Machine Learning',
            'Development and training of machine learning models.'
        ),

        (
            'Natural Language Processing',
            'AI solutions for text processing and language understanding.'
        ),

        (
            'Computer Vision',
            'Image recognition, object detection and image analysis.'
        ),

        (
            'AI Automation',
            'Automation of business processes using artificial intelligence.'
        ),

        (
            'Generative AI',
            'Development of generative AI applications and solutions.'
        ),

        (
            'Predictive Analytics',
            'Data analysis and predictive modelling using AI.'
        ),

        (
            'AI Data Preparation',
            'Cleaning and preparing datasets for artificial intelligence models.'
        ),

        (
            'Intelligent Document Processing',
            'Extracting and analysing information from digital documents.'
        ),

        (
            'AI Workflow Automation',
            'Automating business workflows using intelligent AI solutions.'
        )

    ) AS S(ServiceName, Description)

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.AI_Services A
        WHERE A.ServiceName = S.ServiceName
    );
    ------------------------------------------------
-- STEP 7: PREPARE FREELANCER SERVICES
------------------------------------------------

DECLARE @FreelancerServiceSeed TABLE
(
    FreelancerEmail VARCHAR(255),
    ServiceName VARCHAR(100),
    ServicePrice DECIMAL(10,2)
);

INSERT INTO @FreelancerServiceSeed
VALUES

('Dinelfreelancer@example.com',
 'Machine Learning', 350.00),

('Sarahfreelancer@example.com',
 'AI Chatbot Development', 400.00),

('Michelfreelancer@example.com',
 'Computer Vision', 450.00),

('Esalafreelancer@example.com',
 'Generative AI', 380.00),

('Janithfreelancer@example.com',
 'Predictive Analytics', 420.00),

('Onalifreelancer@example.com',
 'AI Workflow Automation', 500.00),

('Wasanthafreelancer@example.com',
 'AI Data Preparation', 320.00),

('Sahanfreelancer@example.com',
 'Natural Language Processing', 480.00),

('Charithfreelancer@example.com',
 'Intelligent Document Processing', 550.00),

('Ihasfreelancer@example.com',
 'AI Automation', 370.00);


------------------------------------------------
-- STEP 8: CHECK REQUIRED RECORDS EXIST
------------------------------------------------

IF EXISTS
(
    SELECT 1
    FROM @FreelancerServiceSeed FS

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Users U

        INNER JOIN dbo.Roles R
            ON U.RoleID = R.RoleID

        INNER JOIN dbo.Freelancers F
            ON U.UserID = F.UserID

        WHERE U.Email = FS.FreelancerEmail
          AND R.RoleName = 'Freelancer'
    )

    OR NOT EXISTS
    (
        SELECT 1
        FROM dbo.AI_Services S
        WHERE S.ServiceName = FS.ServiceName
    )
)
BEGIN
    THROW 50004,
    'A freelancer or AI service is missing. Check Member 1 and AI service sample data.',
    1;
END;


------------------------------------------------
-- STEP 9: INSERT FREELANCER SERVICES
------------------------------------------------

INSERT INTO dbo.Freelancer_Services
(
    FreelancerID,
    ServiceID,
    ServicePrice
)

SELECT
    F.FreelancerID,
    S.ServiceID,
    FS.ServicePrice

FROM @FreelancerServiceSeed FS

INNER JOIN dbo.Users U
    ON U.Email = FS.FreelancerEmail

INNER JOIN dbo.Roles R
    ON U.RoleID = R.RoleID
    AND R.RoleName = 'Freelancer'

INNER JOIN dbo.Freelancers F
    ON U.UserID = F.UserID

INNER JOIN dbo.AI_Services S
    ON FS.ServiceName = S.ServiceName

WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Freelancer_Services Existing

    WHERE Existing.FreelancerID = F.FreelancerID
      AND Existing.ServiceID = S.ServiceID
);

PRINT 'Freelancer Services sample data inserted successfully.';


    
    
    

    COMMIT TRANSACTION;

    PRINT '10 Client sample records processed successfully.';
    PRINT '10 AI Service sample records processed successfully.';

END TRY

BEGIN CATCH

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;

------------------------------------------------
-- VERIFY FREELANCER SERVICES
------------------------------------------------

SELECT
    U.FullName,
    U.Email,
    S.ServiceName,
    FS.ServicePrice

FROM dbo.Freelancer_Services FS

INNER JOIN dbo.Freelancers F
    ON FS.FreelancerID = F.FreelancerID

INNER JOIN dbo.Users U
    ON F.UserID = U.UserID

INNER JOIN dbo.AI_Services S
    ON FS.ServiceID = S.ServiceID

ORDER BY U.FullName;


------------------------------------------------
-- COUNT FREELANCER SERVICES
------------------------------------------------

SELECT
    COUNT(*) AS TotalFreelancerServices
FROM dbo.Freelancer_Services;

GO






SELECT
    C.ClientID,
    C.UserID,
    U.FullName,
    U.Email,
    C.OrganizationName,
    C.ContactNumber

FROM dbo.Clients C

INNER JOIN dbo.Users U
    ON C.UserID = U.UserID

INNER JOIN dbo.Roles R
    ON U.RoleID = R.RoleID

WHERE R.RoleName = 'Client'

ORDER BY C.ClientID;






SELECT
    ServiceID,
    ServiceName,
    Description

FROM dbo.AI_Services

ORDER BY ServiceID;






SELECT
    'Clients' AS TableName,
    COUNT(*) AS TotalRecords
FROM dbo.Clients

UNION ALL

SELECT
    'AI_Services',
    COUNT(*)
FROM dbo.AI_Services;

GO
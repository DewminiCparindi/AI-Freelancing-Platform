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

    ('Amal Perera',
     'Amalclient@gmail.com',
     'BrightPath Analytics',
     '0722225541',
     'AQAAAAIAAYagAAAAEIKEHUe6pFIFKQ3Fxmk4RiawlRSD2J6XmHGzoOnI4oPBCOQUNOyBQ/0jaFApBSIbRQ=='),

    ('Nadun Silva',
     'Nadunclient@gmail.com',
     'Vertex Digital Studio',
     '0729006945',
     'AQAAAAIAAYagAAAAEM1dmrbmNuqp1E+9IV02o/95eh0jCh6xtNUHiaLdISflVSEmpUD38/qyXrjBH6mylg=='),

    ('Olivia De silva',
     'Oliviaclient@gmail.com',
     'Northstar Healthcare',
     '+0768524798',
     'AQAAAAIAAYagAAAAEM2G+NRGbyJDGcE5k+2KyQw4d638e15wuOILcClUg3tHJijGv07QHyGRx6pC/yl7gQ=='),

    ('Lisara Alwis',
     'Lisaraclient@gmail.com',
     'Ceylon Learning Labs',
     '0724698520',
     'AQAAAAIAAYagAAAAEC7r6U5de7RwrG0ZQfrRnAZ33uaRcoUAzqXizT8iCCLni5gChLjC8kdz84fgLoah5g=='),

    ('Amanda Noel',
     'Amandaclient@gmail.com',
     'GreenLeaf Retail',
     '+0754563210',
     'AQAAAAIAAYagAAAAEFyFKqGZ3CQ94i9Z64ZFumu+jNHSoGnZXxlVuJGXAG+S6PDwi+TQUqxmCUZHPQtANg=='),

    ('Imasha Ruwan',
     'Imashaclient@gmail.com',
     'Apex Finance Group',
     '0744122300',
     'AQAAAAIAAYagAAAAEIeRsyB2Hx2sS+ywspr4RqGSrimxyL1hPGr06jJ0YgufaUCJ9k9marF9T/fr0aQqbQ=='),

    ('Vihas Silva',
     'Vihasclient@gmail.com',
     'Oceanview Logistics',
     '0774002358',
     'AQAAAAIAAYagAAAAEJclzqv7cwofdgRypFWVq80zPG7kJOnQthk4ZGoGOQ080VuiPjHDNafMQX5t+mnifw=='),

    ('Vihanga Heshan',
     'Vihangaclient@gmail.com.com',
     'Nova Media Works',
     '0782005863',
     'AQAAAAIAAYagAAAAECJeIQBoSBEY0kF54Iad6vr7yOoX/B6Hp7uyoMXDvOTAeBpOSh1LWixrnAubhmOukw=='),

    ('Isindu Kumara',
     'Isinduclient@gmail.com',
     'Summit Manufacturing',
     '0768184596',
     'AQAAAAIAAYagAAAAEM+OafFaBVROUdVQinRuA1ce+UMszyvbSB6NkRjsTjwTObkB2emeo/R3H7y1q9nIXQ==');


    
    
    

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

    WHERE U.RoleID = @ClientRoleID

    AND NOT EXISTS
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

        ('AI Model Fine-Tuning',
         'Customizing AI models for specific business requirements.'),

        ('Recommendation Systems',
         'AI-powered product and content recommendation solutions.'),

        ('Data Analytics and Insights',
         'Intelligent data analysis and predictive business insights.')

    ) AS S(ServiceName, Description)

    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.AI_Services A
        WHERE A.ServiceName = S.ServiceName
    );


    
    
    

    COMMIT TRANSACTION;

    PRINT 'Client sample data inserted successfully.';
    PRINT 'AI service sample data inserted successfully.';

END TRY

BEGIN CATCH

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;

GO






SELECT
    C.ClientID,
    U.UserID,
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






SELECT 'Clients' AS TableName,
       COUNT(*) AS TotalRecords
FROM dbo.Clients C
INNER JOIN dbo.Users U ON C.UserID = U.UserID
INNER JOIN dbo.Roles R ON U.RoleID = R.RoleID
WHERE R.RoleName = 'Client'

UNION ALL

SELECT 'AI_Services',
       COUNT(*)
FROM dbo.AI_Services;
USE AIFreelanceDB;
GO

INSERT INTO dbo.Roles (RoleName)
SELECT RoleName
FROM (VALUES
    ('Freelancer'),
    ('Client'),
    ('Admin')
) AS R(RoleName)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Roles
    WHERE Roles.RoleName = R.RoleName
);
GO

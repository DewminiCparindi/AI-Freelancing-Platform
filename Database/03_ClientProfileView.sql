USE AIFreelanceDB;
GO

CREATE OR ALTER VIEW dbo.vw_ClientProfile
AS

SELECT
    c.ClientID,
    u.UserID,
    u.FullName,
    u.Email,
    u.AccountStatus,

    c.OrganizationName,
    c.ContactNumber

FROM dbo.Clients c

INNER JOIN dbo.Users u
    ON c.UserID = u.UserID

INNER JOIN dbo.Roles r
    ON u.RoleID = r.RoleID

WHERE r.RoleName = 'Client';

GO
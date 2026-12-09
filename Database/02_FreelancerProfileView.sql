USE AIFreelanceDB;
GO

CREATE OR ALTER VIEW dbo.vw_FreelancerProfile
AS

SELECT
    f.FreelancerID,
    u.UserID,
    u.FullName,
    u.Email,
    u.AccountStatus,

    f.Biography,
    f.HourlyRate,
    f.ExperienceYears,

    s.SkillID,
    s.SkillName,
    fs.ProficiencyLevel

FROM dbo.Freelancers f

INNER JOIN dbo.Users u
    ON f.UserID = u.UserID

LEFT JOIN dbo.Freelancer_Skills fs
    ON f.FreelancerID = fs.FreelancerID

LEFT JOIN dbo.Skills s
    ON fs.SkillID = s.SkillID

WHERE u.RoleID = (SELECT RoleID FROM dbo.Roles WHERE RoleName = 'Freelancer');
GO
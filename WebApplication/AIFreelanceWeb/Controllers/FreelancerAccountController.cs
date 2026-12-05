using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AIFreelanceWeb.Controllers
{
    [Authorize(Roles = "Freelancer")]
    public class FreelancerAccountController : Controller
    {
        private readonly DatabaseConnection _database;
        private readonly ILogger<FreelancerAccountController> _logger;

        public FreelancerAccountController(
            DatabaseConnection database,
            ILogger<FreelancerAccountController> logger)
        {
            _database = database;
            _logger = logger;
        }

        private bool TryGetFreelancerIdentity(
            out int userId,
            out int freelancerId)
        {
            userId = 0;
            freelancerId = 0;

            var userValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var freelancerValue =
                User.FindFirst("FreelancerId")?.Value;

            return int.TryParse(userValue, out userId)
                && int.TryParse(freelancerValue, out freelancerId);
        }


        // =====================================
        // VIEW FREELANCER PROFILE
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!TryGetFreelancerIdentity(
                out int userId, out int freelancerId))
                return Challenge();

            try
            {
                using var connection = _database.CreateConnection();

                await connection.OpenAsync();

                string sql = @"
                    SELECT
                        u.FullName,
                        u.Email,
                        f.Biography,
                        f.HourlyRate,
                        f.ExperienceYears

                    FROM dbo.Users u

                    INNER JOIN dbo.Freelancers f
                        ON u.UserID = f.UserID

                    WHERE u.UserID = @UserID
                      AND f.FreelancerID = @FreelancerID
                      AND u.RoleID = (SELECT RoleID FROM dbo.Roles WHERE RoleName = 'Freelancer')";
                using var command =
                    new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                command.Parameters.Add(
                    "@FreelancerID", SqlDbType.Int).Value = freelancerId;

                using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound();

                var model = new FreelancerProfileViewModel
                {
                    FullName = reader.GetString(0),
                    Email = reader.GetString(1),

                    Biography = reader.IsDBNull(2)
                        ? null : reader.GetString(2),

                    HourlyRate = reader.IsDBNull(3)
                        ? null : reader.GetDecimal(3),

                    ExperienceYears = reader.IsDBNull(4)
                        ? null : reader.GetInt32(4)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Profile loading failed.");

                return View("Error");
            }
        }


        // =====================================
        // UPDATE FREELANCER PROFILE
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(
            FreelancerProfileViewModel model)
        {
            if (!TryGetFreelancerIdentity(
                out int userId, out int freelancerId))
                return Challenge();

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using var connection = _database.CreateConnection();

                await connection.OpenAsync();

                using var transaction = connection.BeginTransaction();

                try
                {
                    // Update common user information

                    string userSql = @"
                        UPDATE dbo.Users
                        SET FullName = @FullName
                        WHERE UserID = @UserID
                          AND RoleID = (SELECT RoleID FROM dbo.Roles WHERE RoleName = 'Freelancer')";

                    using var userCommand =
                        new SqlCommand(userSql, connection, transaction);

                    userCommand.Parameters.Add(
                        "@FullName", SqlDbType.VarChar, 100)
                        .Value = model.FullName.Trim();

                    userCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value = userId;

                    int userRows =
                        await userCommand.ExecuteNonQueryAsync();


                    // Update freelancer information

                    string freelancerSql = @"
                        UPDATE dbo.Freelancers

                        SET
                            Biography = @Biography,
                            HourlyRate = @HourlyRate,
                            ExperienceYears = @ExperienceYears

                        WHERE FreelancerID = @FreelancerID
                          AND UserID = @UserID";

                    using var freelancerCommand =
                        new SqlCommand(
                            freelancerSql, connection, transaction);

                    freelancerCommand.Parameters.Add(
                        "@Biography", SqlDbType.VarChar, 500)
                        .Value = string.IsNullOrWhiteSpace(model.Biography)
                            ? DBNull.Value
                            : model.Biography.Trim();

                    var rateParameter =
                        freelancerCommand.Parameters.Add(
                            "@HourlyRate", SqlDbType.Decimal);

                    rateParameter.Precision = 10;
                    rateParameter.Scale = 2;

                    rateParameter.Value = model.HourlyRate.HasValue
                        ? (object)model.HourlyRate.Value
                        : DBNull.Value;

                    freelancerCommand.Parameters.Add(
                        "@ExperienceYears", SqlDbType.Int)
                        .Value = model.ExperienceYears.HasValue
                            ? (object)model.ExperienceYears.Value
                            : DBNull.Value;

                    freelancerCommand.Parameters.Add(
                        "@FreelancerID", SqlDbType.Int)
                        .Value = freelancerId;

                    freelancerCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value = userId;

                    int freelancerRows =
                        await freelancerCommand.ExecuteNonQueryAsync();

                    if (userRows != 1 || freelancerRows != 1)
                    {
                        transaction.Rollback();
                        return NotFound();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }

                TempData["ProfileSuccess"] =
                    "Your profile has been updated successfully.";

                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Profile update failed.");

                ModelState.AddModelError(
                    "", "Unable to update your profile.");

                return View(model);
            }
        }
        // =====================================
        // VIEW FREELANCER SKILLS
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Skills()
        {
            if (!TryGetFreelancerIdentity(
                out int userId, out int freelancerId))
                return Challenge();

            var model = new FreelancerSkillsViewModel();

            try
            {
                using var connection = _database.CreateConnection();

                await connection.OpenAsync();

                string sql = @"
            SELECT
                s.SkillID,
                s.SkillName,
                s.Description,

                CASE
                    WHEN fs.FreelancerID IS NULL
                    THEN CAST(0 AS BIT)
                    ELSE CAST(1 AS BIT)
                END AS IsSelected,

                COALESCE(fs.ProficiencyLevel, 'Beginner')
                    AS ProficiencyLevel

            FROM dbo.Skills s

            LEFT JOIN dbo.Freelancer_Skills fs
                ON s.SkillID = fs.SkillID
                AND fs.FreelancerID = @FreelancerID

            ORDER BY s.SkillName";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@FreelancerID", SqlDbType.Int).Value = freelancerId;

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    model.Skills.Add(new FreelancerSkillItemViewModel
                    {
                        SkillID = reader.GetInt32(0),

                        SkillName = reader.GetString(1),

                        Description = reader.IsDBNull(2)
                            ? null : reader.GetString(2),

                        IsSelected = reader.GetBoolean(3),

                        ProficiencyLevel = reader.GetString(4)
                    });
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Skills loading failed.");

                return View("Error");
            }
        }


        // =====================================
        // SAVE FREELANCER SKILLS
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Skills(
            FreelancerSkillsViewModel model)
        {
            if (!TryGetFreelancerIdentity(
                out int userId, out int freelancerId))
                return Challenge();

            if (model.Skills == null || model.Skills.Count == 0)
            {
                ModelState.AddModelError(
                    "", "No skills were submitted.");

                return View(model);
            }

            var selectedSkills = model.Skills
                .Where(s => s.IsSelected)
                .ToList();

            if (selectedSkills.Count == 0)
            {
                ModelState.AddModelError(
                    "", "Please select at least one AI skill.");

                return View(model);
            }

            if (selectedSkills.GroupBy(s => s.SkillID)
                .Any(g => g.Count() > 1))
            {
                ModelState.AddModelError(
                    "", "Duplicate skills were submitted.");

                return View(model);
            }

            string[] allowedLevels =
            {
        "Beginner",
        "Intermediate",
        "Advanced",
        "Expert"
    };

            foreach (var skill in selectedSkills)
            {
                var matchingLevel = allowedLevels.FirstOrDefault(
                    level => string.Equals(
                        level,
                        skill.ProficiencyLevel?.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (matchingLevel == null)
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid proficiency level selected.");

                    return View(model);
                }

                skill.ProficiencyLevel = matchingLevel;
            }

            try
            {
                using var connection = _database.CreateConnection();

                await connection.OpenAsync();

                // Verify that submitted skill IDs exist in the database.

                var validSkillIds = new HashSet<int>();

                using (var skillCheck = new SqlCommand(
                    "SELECT SkillID FROM dbo.Skills",
                    connection))
                {
                    using var reader = await skillCheck.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        validSkillIds.Add(reader.GetInt32(0));
                    }
                }

                if (selectedSkills.Any(
                    s => !validSkillIds.Contains(s.SkillID)))
                {
                    ModelState.AddModelError(
                        "",
                        "One or more selected skills are invalid.");

                    return View(model);
                }

                using var transaction = connection.BeginTransaction();

                try
                {
                    // Remove the freelancer's previous skill selections.

                    string deleteSql = @"
                DELETE FROM dbo.Freelancer_Skills
                WHERE FreelancerID = @FreelancerID";

                    using (var deleteCommand =
                        new SqlCommand(
                            deleteSql, connection, transaction))
                    {
                        deleteCommand.Parameters.Add(
                            "@FreelancerID", SqlDbType.Int)
                            .Value = freelancerId;

                        await deleteCommand.ExecuteNonQueryAsync();
                    }

                    // Save the newly selected skills.

                    string insertSql = @"
                INSERT INTO dbo.Freelancer_Skills
                (
                    FreelancerID,
                    SkillID,
                    ProficiencyLevel
                )
                VALUES
                (
                    @FreelancerID,
                    @SkillID,
                    @ProficiencyLevel
                )";

                    foreach (var skill in selectedSkills)
                    {
                        using var insertCommand =
                            new SqlCommand(
                                insertSql, connection, transaction);

                        insertCommand.Parameters.Add(
                            "@FreelancerID", SqlDbType.Int)
                            .Value = freelancerId;

                        insertCommand.Parameters.Add(
                            "@SkillID", SqlDbType.Int)
                            .Value = skill.SkillID;

                        insertCommand.Parameters.Add(
                            "@ProficiencyLevel", SqlDbType.VarChar, 50)
                            .Value = skill.ProficiencyLevel;

                        await insertCommand.ExecuteNonQueryAsync();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }

                TempData["SkillsSuccess"] =
                    "Your AI skills have been saved successfully.";

                return RedirectToAction(nameof(Skills));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Skills saving failed.");

                ModelState.AddModelError(
                    "",
                    "Unable to save your AI skills.");

                return View(model);
            }
        }
    }
}
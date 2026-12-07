using System;
using System.Data;
using System.Security.Claims;
using System.Threading.Tasks;
using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AIFreelanceWeb.Controllers
{
    [Authorize(Roles = "Client")]
    public class ProjectController : Controller
    {
        private readonly DatabaseConnection _database;
        private readonly ILogger<ProjectController> _logger;

        public ProjectController(
            DatabaseConnection database,
            ILogger<ProjectController> logger)
        {
            _database = database;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> MyProjects(
    string? search = null,
    string? status = null)
        {
            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            search = search?.Trim() ?? string.Empty;
            status = status?.Trim() ?? string.Empty;

            if (search.Length > 255 || status.Length > 20)
            {
                return BadRequest("The search or status value is too long.");
            }

            ViewData["Search"] = search;
            ViewData["Status"] = status;
            ViewData["StatusOptions"] = new List<SelectListItem>();

            var projects = new List<ProjectListItemViewModel>();

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string clientSql = @"
SELECT c.ClientID
FROM dbo.Clients c
INNER JOIN dbo.Users u ON u.UserID = c.UserID
INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
WHERE u.UserID = @UserID
  AND u.AccountStatus = 'Active'
  AND r.RoleName = 'Client';";

                using var clientCommand =
                    new SqlCommand(clientSql, connection);

                clientCommand.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                object? clientResult =
                    await clientCommand.ExecuteScalarAsync();

                if (clientResult is not int clientId)
                {
                    return Forbid();
                }

                // Load available statuses from this client's projects.
                const string statusesSql = @"
SELECT DISTINCT ProjectStatus
FROM dbo.Projects
WHERE ClientID = @ClientID
  AND ProjectStatus IS NOT NULL
  AND LTRIM(RTRIM(ProjectStatus)) <> ''
ORDER BY ProjectStatus;";

                var statusOptions = new List<SelectListItem>();

                using (var statusCommand =
                    new SqlCommand(statusesSql, connection))
                {
                    statusCommand.Parameters.Add(
                        "@ClientID", SqlDbType.Int).Value = clientId;

                    using var statusReader =
                        await statusCommand.ExecuteReaderAsync();

                    while (await statusReader.ReadAsync())
                    {
                        string value = statusReader.GetString(0);

                        statusOptions.Add(new SelectListItem
                        {
                            Value = value,
                            Text = value,
                            Selected = string.Equals(
                                value, status,
                                StringComparison.OrdinalIgnoreCase)
                        });
                    }
                }

                // Preserve an unavailable status from a bookmarked URL.
                if (!string.IsNullOrEmpty(status) &&
                    !statusOptions.Exists(option =>
                        string.Equals(
                            option.Value, status,
                            StringComparison.OrdinalIgnoreCase)))
                {
                    statusOptions.Add(new SelectListItem
                    {
                        Value = status,
                        Text = status + " (no current projects)",
                        Selected = true
                    });
                }

                ViewData["StatusOptions"] = statusOptions;

                // Both filters apply only to projects owned by this client.
                // CHARINDEX treats %, _ and [ as ordinary search characters.
                const string projectsSql = @"
SELECT ProjectID, Title, Budget,
       PostedDate, Deadline, ProjectStatus
FROM dbo.Projects
WHERE ClientID = @ClientID
  AND (
      @Search = N''
      OR CHARINDEX(@Search, Title) > 0
      OR CHARINDEX(@Search, Description) > 0
  )
  AND (@Status = N'' OR ProjectStatus = @Status)
ORDER BY PostedDate DESC, ProjectID DESC;";

                using var command =
                    new SqlCommand(projectsSql, connection);

                command.Parameters.Add(
                    "@ClientID", SqlDbType.Int).Value = clientId;

                command.Parameters.Add(
                    "@Search", SqlDbType.NVarChar, 255).Value = search;

                command.Parameters.Add(
                    "@Status", SqlDbType.NVarChar, 20).Value = status;

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    projects.Add(new ProjectListItemViewModel
                    {
                        ProjectID = reader.GetInt32(0),
                        Title = reader.GetString(1),
                        Budget = reader.IsDBNull(2)
                            ? null : reader.GetDecimal(2),
                        PostedDate = reader.IsDBNull(3)
                            ? null : reader.GetDateTime(3),
                        Deadline = reader.IsDBNull(4)
                            ? null : reader.GetDateTime(4),
                        ProjectStatus = reader.IsDBNull(5)
                            ? string.Empty : reader.GetString(5)
                    });
                }

                return View(projects);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex, "Database error while loading client projects.");

                Response.StatusCode = 503;

                ViewData["LoadError"] =
                    "Your projects could not be loaded. Please try again.";

                return View(new List<ProjectListItemViewModel>());
            }
        }





        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SELECT p.ProjectID, p.Title, p.Description,
                   p.Budget, p.PostedDate, p.Deadline,
                   p.ProjectStatus
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                ProjectDetailsViewModel project;

                // Close this reader before loading requirements.
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (!await reader.ReadAsync())
                    {
                        return NotFound();
                    }

                    project = new ProjectDetailsViewModel
                    {
                        ProjectID = reader.GetInt32(0),
                        Title = reader.GetString(1),
                        Description = reader.IsDBNull(2)
                            ? null : reader.GetString(2),
                        Budget = reader.IsDBNull(3)
                            ? null : reader.GetDecimal(3),
                        PostedDate = reader.IsDBNull(4)
                            ? null : reader.GetDateTime(4),
                        Deadline = reader.IsDBNull(5)
                            ? null : reader.GetDateTime(5),
                        ProjectStatus = reader.IsDBNull(6)
                            ? string.Empty : reader.GetString(6)
                    };
                }

                const string requirementsSql = @"
            SELECT pr.RequirementID, pr.SkillID,
                   s.SkillName, pr.Description
            FROM dbo.Project_Requirements pr
            INNER JOIN dbo.Skills s ON s.SkillID = pr.SkillID
            INNER JOIN dbo.Projects p ON p.ProjectID = pr.ProjectID
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE pr.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client'
            ORDER BY s.SkillName, pr.RequirementID;";

                using var requirementsCommand =
                    new SqlCommand(requirementsSql, connection);

                requirementsCommand.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                requirementsCommand.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                using var requirementsReader =
                    await requirementsCommand.ExecuteReaderAsync();

                while (await requirementsReader.ReadAsync())
                {
                    project.Requirements.Add(
                        new ProjectRequirementListItemViewModel
                        {
                            RequirementID = requirementsReader.GetInt32(0),
                            SkillID = requirementsReader.GetInt32(1),
                            SkillName = requirementsReader.GetString(2),
                            Description = requirementsReader.IsDBNull(3)
                                ? null : requirementsReader.GetString(3)
                        });
                }

                return View(project);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while loading project {ProjectID}.",
                    id);

                return StatusCode(
                    503,
                    "Project details could not be loaded. Please try again.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SELECT p.ProjectID, p.Title, p.Description,
                   p.Budget, p.Deadline, p.ProjectStatus
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound();
                }

                string? status = reader.IsDBNull(5)
                    ? null : reader.GetString(5);

                if (!string.Equals(
                    status, "Open", StringComparison.OrdinalIgnoreCase))
                {
                    return StatusCode(
                        409, "Only open projects can be edited.");
                }

                var model = new ProjectEditViewModel
                {
                    ProjectID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Description = reader.IsDBNull(2)
                        ? null : reader.GetString(2),
                    Budget = reader.IsDBNull(3)
                        ? null : reader.GetDecimal(3),
                    Deadline = reader.IsDBNull(4)
                        ? null : reader.GetDateTime(4)
                };

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex, "Database error while loading project {ProjectID} for editing.",
                    id);

                return StatusCode(
                    503,
                    "The edit form could not be loaded. Please try again.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
    int id, ProjectEditViewModel model)
        {
            if (id <= 0 || id != model.ProjectID)
            {
                return BadRequest();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SET NOCOUNT ON;

            IF DATALENGTH(@Title) > 255
            BEGIN
                ;THROW 50003,
                    'Project title cannot exceed 255 bytes.', 1;
            END;

            IF DATALENGTH(@Description) > 1000
            BEGIN
                ;THROW 50004,
                    'Project description cannot exceed 1000 bytes.', 1;
            END;

            UPDATE p
            SET Title = @Title,
                Description = @Description,
                Budget = @Budget,
                Deadline = @Deadline
            OUTPUT INSERTED.ProjectID
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client'
              AND p.ProjectStatus = 'Open'
              AND @Deadline >= CAST(GETDATE() AS DATE)
              AND (p.PostedDate IS NULL OR @Deadline >= p.PostedDate);";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                command.Parameters.Add(
                    "@Title", SqlDbType.VarChar, -1).Value =
                    model.Title.Trim();

                command.Parameters.Add(
                    "@Description", SqlDbType.VarChar, -1).Value =
                    string.IsNullOrWhiteSpace(model.Description)
                        ? (object)DBNull.Value
                        : model.Description.Trim();

                var budgetParameter = command.Parameters.Add(
                    "@Budget", SqlDbType.Decimal);

                budgetParameter.Precision = 18;
                budgetParameter.Scale = 2;
                budgetParameter.Value = model.Budget!.Value;

                command.Parameters.Add(
                    "@Deadline", SqlDbType.Date).Value =
                    model.Deadline!.Value.Date;

                object? result = await command.ExecuteScalarAsync();

                if (result is not int)
                {
                    Response.StatusCode = 409;

                    ModelState.AddModelError(
                        string.Empty,
                        "Changes were not saved. The project must belong to " +
                        "your active client account, remain Open, and have " +
                        "a deadline on or after today and its posted date.");

                    return View(model);
                }

                TempData["SuccessMessage"] =
                    "Project updated successfully.";

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (SqlException ex) when (
                ex.Number == 50003 || ex.Number == 50004)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex, "Database error while updating project {ProjectID}.", id);

                ModelState.AddModelError(
                    string.Empty,
                    "The project could not be updated. Please try again.");

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SELECT p.ProjectID,
                   p.Title,
                   p.ProjectStatus,
                   (SELECT COUNT(*)
                    FROM dbo.Project_Requirements pr
                    WHERE pr.ProjectID = p.ProjectID)
                       AS RequirementCount,
                   (SELECT COUNT(*)
                    FROM dbo.Proposals proposal
                    WHERE proposal.ProjectID = p.ProjectID)
                       AS ProposalCount
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound();
                }

                var model = new ProjectDeleteViewModel
                {
                    ProjectID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    ProjectStatus = reader.IsDBNull(2)
                        ? string.Empty : reader.GetString(2),
                    RequirementCount = reader.GetInt32(3),
                    ProposalCount = reader.GetInt32(4)
                };

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while loading project {ProjectID} for deletion.",
                    id);

                return StatusCode(
                    503,
                    "The deletion confirmation could not be loaded. Please try again.");
            }
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @FoundID INT;
                DECLARE @Status VARCHAR(20);

                SELECT @FoundID = p.ProjectID,
                       @Status = p.ProjectStatus
                FROM dbo.Projects p WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.Clients c WITH (HOLDLOCK)
                    ON c.ClientID = p.ClientID
                INNER JOIN dbo.Users u WITH (HOLDLOCK)
                    ON u.UserID = c.UserID
                INNER JOIN dbo.Roles r WITH (HOLDLOCK)
                    ON r.RoleID = u.RoleID
                WHERE p.ProjectID = @ProjectID
                  AND u.UserID = @UserID
                  AND u.AccountStatus = 'Active'
                  AND r.RoleName = 'Client';

                IF @FoundID IS NULL
                BEGIN
                    ;THROW 51020, 'Project not available.', 1;
                END;

                IF @Status IS NULL OR @Status <> 'Open'
                BEGIN
                    ;THROW 51021,
                        'Only open projects can be deleted.', 1;
                END;

                IF EXISTS (
                    SELECT 1
                    FROM dbo.Proposals WITH (UPDLOCK, HOLDLOCK)
                    WHERE ProjectID = @ProjectID
                )
                BEGIN
                    ;THROW 51022,
                        'This project has proposals and cannot be deleted.', 1;
                END;

                DELETE FROM dbo.Project_Requirements
                WHERE ProjectID = @ProjectID;

                DELETE FROM dbo.Projects
                WHERE ProjectID = @ProjectID;

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                ;THROW;
            END CATCH;";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                await command.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] =
                    "Project and its requirements were deleted successfully.";

                return RedirectToAction(nameof(MyProjects));
            }
            catch (SqlException ex) when (ex.Number == 51020)
            {
                return NotFound();
            }
            catch (SqlException ex) when (
                ex.Number == 51021 || ex.Number == 51022)
            {
                TempData["DeleteError"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                TempData["DeleteError"] =
                    "This project has related records and cannot be deleted.";

                return RedirectToAction(nameof(Delete), new { id });
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex, "Database error while deleting project {ProjectID}.", id);

                TempData["DeleteError"] =
                    "The project could not be deleted. Please try again.";

                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> AddRequirement(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SELECT p.Title, p.ProjectStatus
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                var model = new ProjectRequirementFormViewModel
                {
                    ProjectID = id
                };

                // Close this reader before querying the skill choices.
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (!await reader.ReadAsync())
                    {
                        return NotFound();
                    }

                    model.ProjectTitle = reader.GetString(0);

                    string? status = reader.IsDBNull(1)
                        ? null : reader.GetString(1);

                    if (!string.Equals(
                        status, "Open", StringComparison.OrdinalIgnoreCase))
                    {
                        return StatusCode(
                            409,
                            "Requirements can only be added to open projects.");
                    }
                }

                await LoadRequirementSkillsAsync(connection, model);

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while loading requirements form for project {ProjectID}.",
                    id);

                return StatusCode(
                    503,
                    "The requirement form could not be loaded. Please try again.");
            }
        }

        private async Task LoadRequirementSkillsAsync(
            SqlConnection connection,
            ProjectRequirementFormViewModel model)
        {
            const string sql = @"
        SELECT SkillID, SkillName
        FROM dbo.Skills
        ORDER BY SkillName;";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            model.Skills.Clear();

            while (await reader.ReadAsync())
            {
                model.Skills.Add(new SelectListItem
                {
                    Value = reader.GetInt32(0).ToString(),
                    Text = reader.GetString(1)
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRequirement(
    int id, ProjectRequirementFormViewModel model)
        {
            if (id <= 0 || id != model.ProjectID)
            {
                return BadRequest();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                // Reload trusted project information for the form.
                const string projectSql = @"
            SELECT p.Title, p.ProjectStatus
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using (var projectCommand =
                    new SqlCommand(projectSql, connection))
                {
                    projectCommand.Parameters.Add(
                        "@ProjectID", SqlDbType.Int).Value = id;

                    projectCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value = userId;

                    using var reader =
                        await projectCommand.ExecuteReaderAsync();

                    if (!await reader.ReadAsync())
                    {
                        return NotFound();
                    }

                    model.ProjectTitle = reader.GetString(0);

                    string? status = reader.IsDBNull(1)
                        ? null : reader.GetString(1);

                    if (!string.Equals(
                        status, "Open", StringComparison.OrdinalIgnoreCase))
                    {
                        return StatusCode(
                            409,
                            "Requirements can only be added to open projects.");
                    }
                }

                await LoadRequirementSkillsAsync(connection, model);

                if (model.SkillID.HasValue &&
                    !model.Skills.Exists(
                        skill => skill.Value == model.SkillID.Value.ToString()))
                {
                    ModelState.AddModelError(
                        nameof(model.SkillID),
                        "Select an existing skill.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                const string insertSql = @"
            SET NOCOUNT ON;

            IF DATALENGTH(@Description) > 255
            BEGIN
                ;THROW 51030,
                    'Requirement description cannot exceed 255 bytes.', 1;
            END;

            INSERT INTO dbo.Project_Requirements
                (ProjectID, SkillID, Description)
            OUTPUT INSERTED.RequirementID
            SELECT p.ProjectID, s.SkillID, @Description
            FROM dbo.Projects p
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            CROSS JOIN dbo.Skills s
            WHERE p.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client'
              AND p.ProjectStatus = 'Open'
              AND s.SkillID = @SkillID;";

                using var command = new SqlCommand(insertSql, connection);

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                command.Parameters.Add(
                    "@SkillID", SqlDbType.Int).Value = model.SkillID!.Value;

                command.Parameters.Add(
                    "@Description", SqlDbType.VarChar, -1).Value =
                    string.IsNullOrWhiteSpace(model.Description)
                        ? (object)DBNull.Value
                        : model.Description.Trim();

                try
                {
                    object? result = await command.ExecuteScalarAsync();

                    if (result is not int)
                    {
                        Response.StatusCode = 409;

                        ModelState.AddModelError(
                            string.Empty,
                            "The requirement was not saved. The project or " +
                            "selected skill may have changed. Reload the page.");

                        return View(model);
                    }
                }
                catch (SqlException ex) when (ex.Number == 51030)
                {
                    ModelState.AddModelError(
                        nameof(model.Description), ex.Message);

                    return View(model);
                }

                TempData["SuccessMessage"] =
                    "Project requirement added successfully.";

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while adding a requirement to project {ProjectID}.",
                    id);

                return StatusCode(
                    503,
                    "The requirement could not be saved. Please return to " +
                    "the project details and check its requirements before retrying.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditRequirement(int id)
        {
            // Here, id identifies the requirement.
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
            SELECT pr.RequirementID, pr.ProjectID,
                   pr.SkillID, pr.Description,
                   p.Title, p.ProjectStatus
            FROM dbo.Project_Requirements pr
            INNER JOIN dbo.Projects p ON p.ProjectID = pr.ProjectID
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE pr.RequirementID = @RequirementID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@RequirementID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                ProjectRequirementEditViewModel model;

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (!await reader.ReadAsync())
                    {
                        return NotFound();
                    }

                    string? status = reader.IsDBNull(5)
                        ? null : reader.GetString(5);

                    if (!string.Equals(
                        status, "Open", StringComparison.OrdinalIgnoreCase))
                    {
                        return StatusCode(
                            409,
                            "Requirements can only be edited on open projects.");
                    }

                    model = new ProjectRequirementEditViewModel
                    {
                        RequirementID = reader.GetInt32(0),
                        ProjectID = reader.GetInt32(1),
                        SkillID = reader.GetInt32(2),
                        Description = reader.IsDBNull(3)
                            ? null : reader.GetString(3),
                        ProjectTitle = reader.GetString(4)
                    };
                }

                await LoadRequirementSkillsAsync(connection, model);

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while loading requirement {RequirementID} for editing.",
                    id);

                return StatusCode(
                    503,
                    "The requirement edit form could not be loaded. Please try again.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRequirement(
    int id, ProjectRequirementEditViewModel model)
        {
            if (id <= 0 || id != model.RequirementID)
            {
                return BadRequest();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                // Retrieve the requirement's actual project and owner.
                const string lookupSql = @"
            SELECT pr.ProjectID, p.Title, p.ProjectStatus
            FROM dbo.Project_Requirements pr
            INNER JOIN dbo.Projects p ON p.ProjectID = pr.ProjectID
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            WHERE pr.RequirementID = @RequirementID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client';";

                using (var lookupCommand =
                    new SqlCommand(lookupSql, connection))
                {
                    lookupCommand.Parameters.Add(
                        "@RequirementID", SqlDbType.Int).Value = id;

                    lookupCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value = userId;

                    using var reader =
                        await lookupCommand.ExecuteReaderAsync();

                    if (!await reader.ReadAsync())
                    {
                        return NotFound();
                    }

                    int actualProjectId = reader.GetInt32(0);

                    if (model.ProjectID != actualProjectId)
                    {
                        return BadRequest();
                    }

                    model.ProjectTitle = reader.GetString(1);

                    string? status = reader.IsDBNull(2)
                        ? null : reader.GetString(2);

                    if (!string.Equals(
                        status, "Open", StringComparison.OrdinalIgnoreCase))
                    {
                        return StatusCode(
                            409,
                            "Requirements can only be edited on open projects.");
                    }
                }

                await LoadRequirementSkillsAsync(connection, model);

                if (model.SkillID.HasValue &&
                    !model.Skills.Exists(
                        skill => skill.Value == model.SkillID.Value.ToString()))
                {
                    ModelState.AddModelError(
                        nameof(model.SkillID),
                        "Select an existing skill.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                const string updateSql = @"
            SET NOCOUNT ON;

            IF DATALENGTH(@Description) > 255
            BEGIN
                ;THROW 51030,
                    'Requirement description cannot exceed 255 bytes.', 1;
            END;

            UPDATE pr
            SET SkillID = s.SkillID,
                Description = @Description
            OUTPUT INSERTED.RequirementID
            FROM dbo.Project_Requirements pr
            INNER JOIN dbo.Projects p ON p.ProjectID = pr.ProjectID
            INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
            INNER JOIN dbo.Users u ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
            CROSS JOIN dbo.Skills s
            WHERE pr.RequirementID = @RequirementID
              AND pr.ProjectID = @ProjectID
              AND u.UserID = @UserID
              AND u.AccountStatus = 'Active'
              AND r.RoleName = 'Client'
              AND p.ProjectStatus = 'Open'
              AND s.SkillID = @SkillID;";

                using var command = new SqlCommand(updateSql, connection);

                command.Parameters.Add(
                    "@RequirementID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int).Value = model.ProjectID;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                command.Parameters.Add(
                    "@SkillID", SqlDbType.Int).Value = model.SkillID!.Value;

                command.Parameters.Add(
                    "@Description", SqlDbType.VarChar, -1).Value =
                    string.IsNullOrWhiteSpace(model.Description)
                        ? (object)DBNull.Value
                        : model.Description.Trim();

                try
                {
                    object? result = await command.ExecuteScalarAsync();

                    if (result is not int)
                    {
                        Response.StatusCode = 409;

                        ModelState.AddModelError(
                            string.Empty,
                            "Changes were not saved. The requirement, project " +
                            "or selected skill may have changed. Reload the page.");

                        return View(model);
                    }
                }
                catch (SqlException ex) when (ex.Number == 51030)
                {
                    ModelState.AddModelError(
                        nameof(model.Description), ex.Message);

                    return View(model);
                }

                TempData["SuccessMessage"] =
                    "Project requirement updated successfully.";

                return RedirectToAction(
                    nameof(Details), new { id = model.ProjectID });
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while updating requirement {RequirementID}.",
                    id);

                return StatusCode(
                    503,
                    "The requirement could not be updated. Please return to " +
                    "the project details and check it before retrying.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> DeleteRequirement(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                const string sql = @"
SELECT pr.RequirementID, pr.ProjectID, p.Title,
       s.SkillName, pr.Description, p.ProjectStatus
FROM dbo.Project_Requirements pr
INNER JOIN dbo.Projects p ON p.ProjectID = pr.ProjectID
INNER JOIN dbo.Skills s ON s.SkillID = pr.SkillID
INNER JOIN dbo.Clients c ON c.ClientID = p.ClientID
INNER JOIN dbo.Users u ON u.UserID = c.UserID
INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
WHERE pr.RequirementID = @RequirementID
  AND u.UserID = @UserID
  AND u.AccountStatus = 'Active'
  AND r.RoleName = 'Client';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@RequirementID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound();
                }

                var model = new ProjectRequirementDeleteViewModel
                {
                    RequirementID = reader.GetInt32(0),
                    ProjectID = reader.GetInt32(1),
                    ProjectTitle = reader.GetString(2),
                    SkillName = reader.GetString(3),
                    Description = reader.IsDBNull(4)
                        ? null : reader.GetString(4),
                    ProjectStatus = reader.IsDBNull(5)
                        ? string.Empty : reader.GetString(5)
                };

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while loading requirement {RequirementID} for deletion.",
                    id);

                return StatusCode(
                    503,
                    "The requirement could not be loaded. Please try again.");
            }
        }

        [HttpPost]
        [ActionName("DeleteRequirement")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRequirementConfirmed(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) || userId <= 0)
            {
                return Forbid();
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                // Recheck ownership and open status during deletion.
                const string sql = @"
SET NOCOUNT ON;

DELETE pr
OUTPUT deleted.ProjectID
FROM dbo.Project_Requirements pr
INNER JOIN dbo.Projects p WITH (UPDLOCK, HOLDLOCK)
    ON p.ProjectID = pr.ProjectID
INNER JOIN dbo.Clients c WITH (HOLDLOCK)
    ON c.ClientID = p.ClientID
INNER JOIN dbo.Users u WITH (HOLDLOCK)
    ON u.UserID = c.UserID
INNER JOIN dbo.Roles r WITH (HOLDLOCK)
    ON r.RoleID = u.RoleID
WHERE pr.RequirementID = @RequirementID
  AND u.UserID = @UserID
  AND u.AccountStatus = 'Active'
  AND r.RoleName = 'Client'
  AND p.ProjectStatus = 'Open';";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@RequirementID", SqlDbType.Int).Value = id;

                command.Parameters.Add(
                    "@UserID", SqlDbType.Int).Value = userId;

                object? result = await command.ExecuteScalarAsync();

                if (result is not int projectId)
                {
                    return StatusCode(
                        409,
                        "The requirement could not be deleted. It may no longer exist, " +
                        "you may no longer have access, or the project may no longer be open.");
                }

                TempData["SuccessMessage"] =
                    "The requirement was deleted successfully.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = projectId });
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while deleting requirement {RequirementID}.",
                    id);

                TempData["RequirementDeleteError"] =
                    "Deletion could not be confirmed. Check the project's requirements before trying again.";

                return RedirectToAction(
                    nameof(DeleteRequirement),
                    new { id });
            }
        }


        [HttpGet]
        public IActionResult Create()
        {
            return View(new ProjectFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ProjectFormViewModel model)
        {
            // Read the user ID from the authenticated account.
            string? userIdText =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdText, out int userId) ||
                userId <= 0)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                using var connection = _database.CreateConnection();
                await connection.OpenAsync();

                using var command = new SqlCommand(
                    "dbo.usp_CreateProject", connection);

                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.Add(
                    "@ActingUserID", SqlDbType.Int).Value = userId;

                command.Parameters.Add(
                    "@Title", SqlDbType.VarChar, -1).Value =
                    model.Title.Trim();

                command.Parameters.Add(
                    "@Description", SqlDbType.VarChar, -1).Value =
                    string.IsNullOrWhiteSpace(model.Description)
                        ? (object)DBNull.Value
                        : model.Description.Trim();

                var budgetParameter = command.Parameters.Add(
                    "@Budget", SqlDbType.Decimal);

                budgetParameter.Precision = 18;
                budgetParameter.Scale = 2;
                budgetParameter.Value = model.Budget!.Value;

                command.Parameters.Add(
                    "@Deadline", SqlDbType.Date).Value =
                    model.Deadline!.Value.Date;

                var projectIdParameter = command.Parameters.Add(
                    "@ProjectID", SqlDbType.Int);

                projectIdParameter.Direction =
                    ParameterDirection.Output;

                await command.ExecuteNonQueryAsync();

                int projectId = (int)projectIdParameter.Value;

                TempData["SuccessMessage"] =
                    $"Project #{projectId} was created successfully.";

                // Show the client's projects after successful creation.
                return RedirectToAction(nameof(MyProjects));

            }
            catch (SqlException ex) when (
                ex.Number >= 50001 && ex.Number <= 50006)
            {
                // These are the validation errors from our procedure.
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex, "Database error while creating a project.");

                ModelState.AddModelError(
                    string.Empty,
                    "The project could not be saved. Please try again.");

                return View(model);
            }
        }
    }
}
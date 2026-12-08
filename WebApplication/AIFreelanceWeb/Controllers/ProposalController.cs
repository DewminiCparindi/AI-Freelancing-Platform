using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace AIFreelanceWeb.Controllers
{
    [Authorize(Roles = "Freelancer")]
    public class ProposalController : Controller
    {
        private readonly DatabaseConnection _databaseConnection;
        private readonly ILogger<ProposalController> _logger;

        public ProposalController(
            DatabaseConnection databaseConnection,
            ILogger<ProposalController> logger)
        {
            _databaseConnection = databaseConnection;
            _logger = logger;
        }

        // Display available open projects
        public async Task<IActionResult> BrowseProjects()
        {
            var projects = new List<ProjectListItemViewModel>();

            try
            {
                using (SqlConnection connection =
                    _databaseConnection.CreateConnection())
                {
                    await connection.OpenAsync();

                    string query = @"
                        SELECT
                            ProjectID,
                            Title,
                            Description,
                            Budget,
                            PostedDate,
                            Deadline,
                            ProjectStatus
                        FROM Projects
                        WHERE ProjectStatus = @ProjectStatus
                        ORDER BY PostedDate DESC";

                    using (SqlCommand command =
                        new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@ProjectStatus", "Open");

                        using (SqlDataReader reader =
                            await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                projects.Add(
                                    new ProjectListItemViewModel
                                    {
                                        ProjectID = reader.GetInt32(0),
                                        Title = reader.GetString(1),

                                        Description =
                                            reader.IsDBNull(2)
                                            ? null
                                            : reader.GetString(2),

                                        Budget =
                                            reader.IsDBNull(3)
                                            ? null
                                            : reader.GetDecimal(3),

                                        PostedDate =
                                            reader.IsDBNull(4)
                                            ? null
                                            : reader.GetDateTime(4),

                                        Deadline =
                                            reader.IsDBNull(5)
                                            ? null
                                            : reader.GetDateTime(5),

                                        ProjectStatus =
                                            reader.IsDBNull(6)
                                            ? string.Empty
                                            : reader.GetString(6)
                                    });
                            }
                        }
                    }
                }

                return View(projects);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Error loading available projects.");

                TempData["ErrorMessage"] =
                    "Unable to load projects. Please try again.";

                return View(projects);
            }
        }


        // Display proposals submitted by the logged-in freelancer
public async Task<IActionResult> MyProposals()
{
    var proposals = new List<ProposalListItemViewModel>();

    var freelancerIdValue = User.FindFirst("FreelancerId")?.Value;

    if (!int.TryParse(freelancerIdValue, out int freelancerId)
        || freelancerId <= 0)
    {
        return Forbid();
    }

    try
    {
        using (SqlConnection connection =
            _databaseConnection.CreateConnection())
        {
            await connection.OpenAsync();

           string query = @"
    SELECT
        p.ProposalID,
        p.ProjectID,
        pr.Title AS ProjectTitle,
        p.FreelancerID,
        u.FullName AS FreelancerName,
        p.ProposedAmount,
        p.ProposalDescription,
        p.SubmittedDate,
        p.ProposalStatus
    FROM Proposals p
    INNER JOIN Projects pr
        ON p.ProjectID = pr.ProjectID
    INNER JOIN Freelancers f
        ON p.FreelancerID = f.FreelancerID
    INNER JOIN Users u
        ON f.UserID = u.UserID
    WHERE p.FreelancerID = @FreelancerID
    ORDER BY p.SubmittedDate DESC";

            using (SqlCommand command =
                new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@FreelancerID",
                    System.Data.SqlDbType.Int).Value = freelancerId;

                using (SqlDataReader reader =
                    await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        proposals.Add(new ProposalListItemViewModel
{
    ProposalID = reader.GetInt32(0),
    ProjectID = reader.GetInt32(1),
    ProjectTitle = reader.GetString(2),
    FreelancerID = reader.GetInt32(3),
    FreelancerName = reader.IsDBNull(4)
        ? string.Empty
        : reader.GetString(4),
    ProposedAmount = reader.IsDBNull(5)
        ? null
        : reader.GetDecimal(5),
    ProposalDescription = reader.IsDBNull(6)
        ? null
        : reader.GetString(6),
    SubmittedDate = reader.IsDBNull(7)
        ? null
        : reader.GetDateTime(7),
    ProposalStatus = reader.IsDBNull(8)
        ? string.Empty
        : reader.GetString(8)
});
                    }
                }
            }
        }

        return View(proposals);
    }
    catch (Exception exception)
    {
        _logger.LogError(
            exception,
            "Error loading freelancer proposals.");

        TempData["ErrorMessage"] =
            "Unable to load your proposals. Please try again.";

        return View(proposals);
    }
}

        // Display the proposal submission form
[HttpGet]
public async Task<IActionResult> Create(int projectId)
{
    try
    {
        using (SqlConnection connection =
            _databaseConnection.CreateConnection())
        {
            await connection.OpenAsync();

            string query = @"
                SELECT Title
                FROM Projects
                WHERE ProjectID = @ProjectID
                AND ProjectStatus = @ProjectStatus";

            using (SqlCommand command =
                new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@ProjectID",
                    System.Data.SqlDbType.Int).Value = projectId;

                command.Parameters.Add(
                    "@ProjectStatus",
                    System.Data.SqlDbType.VarChar, 20).Value = "Open";

                var result = await command.ExecuteScalarAsync();

                if (result == null)
                {
                    TempData["ErrorMessage"] =
                        "This project is not available for proposals.";

                    return RedirectToAction(nameof(BrowseProjects));
                }

                ViewBag.ProjectTitle = result.ToString();

                var model = new ProposalFormViewModel
                {
                    ProjectID = projectId
                };

                return View(model);
            }
        }
    }
    catch (Exception exception)
    {
        _logger.LogError(
            exception,
            "Error opening proposal form.");

        TempData["ErrorMessage"] =
            "Unable to open the proposal form.";

        return RedirectToAction(nameof(BrowseProjects));
    }
}

// Save the submitted proposal
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(ProposalFormViewModel model)
{
    // Get the logged-in freelancer ID
    var freelancerIdValue =
        User.FindFirst("FreelancerId")?.Value;

    if (!int.TryParse(freelancerIdValue, out int freelancerId)
        || freelancerId <= 0)
    {
        return Forbid();
    }

    if (!ModelState.IsValid)
    {
        return View(model);
    }

    try
    {
        using (SqlConnection connection =
            _databaseConnection.CreateConnection())
        {
            await connection.OpenAsync();

            using (SqlTransaction transaction =
                (SqlTransaction)await connection.BeginTransactionAsync())
            {
                try
                {
                    // Check whether the project is still open
                    string checkQuery = @"
                        SELECT ProjectID
                        FROM Projects WITH (UPDLOCK, HOLDLOCK)
                        WHERE ProjectID = @ProjectID
                        AND ProjectStatus = @ProjectStatus";

                    using (SqlCommand checkCommand =
                        new SqlCommand(
                            checkQuery,
                            connection,
                            transaction))
                    {
                        checkCommand.Parameters.Add(
                            "@ProjectID",
                            System.Data.SqlDbType.Int).Value =
                            model.ProjectID;

                        checkCommand.Parameters.Add(
                            "@ProjectStatus",
                            System.Data.SqlDbType.VarChar, 20).Value =
                            "Open";

                        var projectResult =
                            await checkCommand.ExecuteScalarAsync();

                        if (projectResult == null)
                        {
                            await transaction.RollbackAsync();

                            ModelState.AddModelError(
                                string.Empty,
                                "This project is no longer available.");

                            return View(model);
                        }
                    }

                    // Insert the proposal into the database
                    string insertQuery = @"
                        INSERT INTO Proposals
                        (
                            ProjectID,
                            FreelancerID,
                            ProposedAmount,
                            ProposalDescription,
                            SubmittedDate,
                            ProposalStatus
                        )
                        VALUES
                        (
                            @ProjectID,
                            @FreelancerID,
                            @ProposedAmount,
                            @ProposalDescription,
                            CAST(GETDATE() AS DATE),
                            @ProposalStatus
                        )";

                    using (SqlCommand insertCommand =
                        new SqlCommand(
                            insertQuery,
                            connection,
                            transaction))
                    {
                        insertCommand.Parameters.Add(
                            "@ProjectID",
                            System.Data.SqlDbType.Int).Value =
                            model.ProjectID;

                        insertCommand.Parameters.Add(
                            "@FreelancerID",
                            System.Data.SqlDbType.Int).Value =
                            freelancerId;

                        var amountParameter =
                            insertCommand.Parameters.Add(
                                "@ProposedAmount",
                                System.Data.SqlDbType.Decimal);

                        amountParameter.Precision = 12;
                        amountParameter.Scale = 2;
                        amountParameter.Value =
                            model.ProposedAmount!.Value;

                        insertCommand.Parameters.Add(
                            "@ProposalDescription",
                            System.Data.SqlDbType.VarChar,
                            1000).Value =
                            model.ProposalDescription;

                        insertCommand.Parameters.Add(
                            "@ProposalStatus",
                            System.Data.SqlDbType.VarChar,
                            20).Value = "Pending";

                        await insertCommand.ExecuteNonQueryAsync();
                    }

                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] =
                        "Your proposal was submitted successfully.";

                            return RedirectToAction(nameof(MyProposals));
                        }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
        }
    }
    catch (Exception exception)
    {
        _logger.LogError(
            exception,
            "Error submitting proposal.");

        ModelState.AddModelError(
            string.Empty,
            "Unable to submit your proposal. Please try again.");

        return View(model);
    }
}
    }
}
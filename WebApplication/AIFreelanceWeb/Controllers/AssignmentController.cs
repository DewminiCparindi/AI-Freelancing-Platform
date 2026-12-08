using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AIFreelanceWeb.Controllers
{
    [Authorize(Roles = "Freelancer")]
    public class AssignmentController : Controller
    {
        private readonly DatabaseConnection _database;
        private readonly ILogger<AssignmentController> _logger;

        public AssignmentController(
            DatabaseConnection database,
            ILogger<AssignmentController> logger)
        {
            _database = database;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> MyAssignments()
        {
            var freelancerIdValue = User.FindFirst("FreelancerId")?.Value;

            if (!int.TryParse(freelancerIdValue, out int freelancerId)
                || freelancerId <= 0)
            {
                return Forbid();
            }

            var assignments = new List<AssignmentDetailsViewModel>();

            try
            {
                using var connection = _database.CreateConnection();

                await connection.OpenAsync();

                string query = @"
                    SELECT
                        a.AssignmentID,
                        a.ProposalID,
                        p.ProjectID,
                        pr.Title,
                        p.FreelancerID,
                        u.FullName,
                        a.AgreedAmount,
                        a.StartDate,
                        a.EndDate,
                        a.AssignmentStatus,
                        a.PaymentStatus
                    FROM Assignments a
                    INNER JOIN Proposals p
                        ON a.ProposalID = p.ProposalID
                    INNER JOIN Projects pr
                        ON p.ProjectID = pr.ProjectID
                    INNER JOIN Freelancers f
                        ON p.FreelancerID = f.FreelancerID
                    INNER JOIN Users u
                        ON f.UserID = u.UserID
                    WHERE p.FreelancerID = @FreelancerID
                    ORDER BY a.AssignmentID DESC";

                using var command = new SqlCommand(query, connection);

                command.Parameters.Add(
                    "@FreelancerID", SqlDbType.Int).Value = freelancerId;

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    assignments.Add(new AssignmentDetailsViewModel
                    {
                        AssignmentID = reader.GetInt32(0),
                        ProposalID = reader.GetInt32(1),
                        ProjectID = reader.GetInt32(2),
                        ProjectTitle = reader.GetString(3),
                        FreelancerID = reader.GetInt32(4),
                        FreelancerName = reader.GetString(5),

                        AgreedAmount = reader.IsDBNull(6)
                            ? null
                            : reader.GetDecimal(6),

                        StartDate = reader.IsDBNull(7)
                            ? null
                            : reader.GetDateTime(7),

                        EndDate = reader.IsDBNull(8)
                            ? null
                            : reader.GetDateTime(8),

                        AssignmentStatus = reader.GetString(9),
                        PaymentStatus = reader.GetString(10)
                    });
                }

                return View(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading freelancer assignments.");

                TempData["ErrorMessage"] =
                    "Unable to load assignments. Please try again.";

                return View(assignments);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int assignmentId,
            string assignmentStatus)
        {
            var freelancerIdValue = User.FindFirst("FreelancerId")?.Value;

            if (!int.TryParse(freelancerIdValue, out int freelancerId)
                || freelancerId <= 0)
            {
                return Forbid();
            }

            if (assignmentId <= 0)
            {
                return BadRequest();
            }

            string[] allowedStatuses =
            {
                "In Progress",
                "Completed",
                "Cancelled"
            };

            if (string.IsNullOrWhiteSpace(assignmentStatus)
                || !allowedStatuses.Contains(assignmentStatus))
            {
                TempData["ErrorMessage"] = "Invalid assignment status.";

                return RedirectToAction(nameof(MyAssignments));
            }

            try
            {
                using var connection = _database.CreateConnection();

                await connection.OpenAsync();

                string query = @"
                    UPDATE Assignments
                    SET AssignmentStatus = @AssignmentStatus
                    WHERE AssignmentID = @AssignmentID
                    AND EXISTS
                    (
                        SELECT 1
                        FROM Proposals p
                        WHERE p.ProposalID = Assignments.ProposalID
                        AND p.FreelancerID = @FreelancerID
                    )";

                using var command = new SqlCommand(query, connection);

                command.Parameters.Add(
                    "@AssignmentStatus", SqlDbType.VarChar, 20)
                    .Value = assignmentStatus;

                command.Parameters.Add(
                    "@AssignmentID", SqlDbType.Int)
                    .Value = assignmentId;

                command.Parameters.Add(
                    "@FreelancerID", SqlDbType.Int)
                    .Value = freelancerId;

                int affectedRows = await command.ExecuteNonQueryAsync();

                if (affectedRows == 1)
                {
                    TempData["SuccessMessage"] =
                        "Assignment status updated successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        "Assignment not found or you are not authorized to update it.";
                }

                return RedirectToAction(nameof(MyAssignments));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating assignment status.");

                TempData["ErrorMessage"] =
                    "Unable to update assignment status.";

                return RedirectToAction(nameof(MyAssignments));
            }
        }
    }
}
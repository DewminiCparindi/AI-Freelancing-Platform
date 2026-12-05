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

                // Redirect so refreshing does not resubmit the form.
                return RedirectToAction(nameof(Create));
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
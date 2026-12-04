using System.Data;
using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data;
using Microsoft.Data.SqlClient;
using System;

namespace AIFreelanceWeb.Controllers
{
    public class FreelancerController : Controller
    {
        private readonly DatabaseConnection _database;
        private readonly ILogger<FreelancerController> _logger;

        public FreelancerController(
            DatabaseConnection database,
            ILogger<FreelancerController> logger)
        {
            _database = database;
            _logger = logger;
        }

        // Display registration page
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // Process freelancer registration
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(
            FreelancerRegistrationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string email = model.Email.Trim();

            using var connection = _database.CreateConnection();

            SqlTransaction? transaction = null;

            try
            {
                connection.Open();

                // Check whether email already exists
                using (var checkCommand = new SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email",
                    connection))
                {
                    checkCommand.Parameters.Add(
                        "@Email", SqlDbType.VarChar, 255).Value = email;

                    int count = Convert.ToInt32(
                        checkCommand.ExecuteScalar());

                    if (count > 0)
                    {
                        ModelState.AddModelError(
                            "Email",
                            "This email address is already registered.");

                        return View(model);
                    }
                }

                // Begin database transaction
                transaction = connection.BeginTransaction();

                // Securely hash the password
                var passwordHasher =
                    new PasswordHasher<FreelancerRegistrationViewModel>();

                string passwordHash =
                    passwordHasher.HashPassword(model, model.Password);

                // Insert into Users table
                int userId;

                using (var userCommand = new SqlCommand(
                    @"INSERT INTO dbo.Users
                      (RoleID, FullName, Email, PasswordHash)
                      OUTPUT INSERTED.UserID
                      VALUES
                      (@RoleID, @FullName, @Email, @PasswordHash)",
                    connection, transaction))
                {
                    userCommand.Parameters.Add(
                        "@RoleID", SqlDbType.Int).Value = 1;

                    userCommand.Parameters.Add(
                        "@FullName", SqlDbType.VarChar, 100)
                        .Value = model.FullName.Trim();

                    userCommand.Parameters.Add(
                        "@Email", SqlDbType.VarChar, 255)
                        .Value = email;

                    userCommand.Parameters.Add(
                        "@PasswordHash", SqlDbType.VarChar, 255)
                        .Value = passwordHash;

                    userId = Convert.ToInt32(
                        userCommand.ExecuteScalar());
                }

                // Insert into Freelancers table
                using (var freelancerCommand = new SqlCommand(
                    @"INSERT INTO dbo.Freelancers
                      (UserID, Biography, HourlyRate, ExperienceYears)
                      VALUES
                      (@UserID, @Biography, @HourlyRate, @ExperienceYears)",
                    connection, transaction))
                {
                    freelancerCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value = userId;

                    freelancerCommand.Parameters.Add(
                        "@Biography", SqlDbType.VarChar, 500).Value =
                        string.IsNullOrWhiteSpace(model.Biography)
                            ? DBNull.Value
                            : model.Biography.Trim();

                    var rateParameter = freelancerCommand.Parameters.Add(
                        "@HourlyRate", SqlDbType.Decimal);

                    rateParameter.Precision = 10;
                    rateParameter.Scale = 2;
                    rateParameter.Value = model.HourlyRate.HasValue
                        ? (object)model.HourlyRate.Value
                        : DBNull.Value;

                    freelancerCommand.Parameters.Add(
                        "@ExperienceYears", SqlDbType.Int).Value =
                        model.ExperienceYears.HasValue
                            ? (object)model.ExperienceYears.Value
                            : DBNull.Value;

                    freelancerCommand.ExecuteNonQuery();
                }

                // Save both records
                transaction.Commit();

                ViewBag.Message =
                    "Freelancer registration completed successfully!";

                return View(new FreelancerRegistrationViewModel());
            }
            catch (SqlException ex)
            {
                try
                {
                    transaction?.Rollback();
                }
                catch (Exception rollbackException)
                {
                    _logger.LogError(
                        rollbackException,
                        "Registration rollback failed.");
                }

                _logger.LogError(ex, "Freelancer registration failed.");

                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    ModelState.AddModelError(
                        "Email",
                        "This email address is already registered.");
                }
                else
                {
                    ModelState.AddModelError(
                        "",
                        "A database error occurred. Please try again.");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                try
                {
                    transaction?.Rollback();
                }
                catch (Exception rollbackException)
                {
                    _logger.LogError(
                        rollbackException,
                        "Registration rollback failed.");
                }

                _logger.LogError(ex, "Unexpected registration error.");

                ModelState.AddModelError(
                    "",
                    "Registration could not be completed.");

                return View(model);
            }
            finally
            {
                transaction?.Dispose();
            }
        }
    }
}
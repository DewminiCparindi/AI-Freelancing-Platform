using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Claims;
using System.Threading.Tasks;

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
                // DISPLAY LOGIN PAGE
                [HttpGet]
                public IActionResult Login()
                {
                    return View();
                }


                // PROCESS LOGIN
                [HttpPost]
                [ValidateAntiForgeryToken]
                public async Task<IActionResult> Login(FreelancerLoginViewModel model)
                {
                    if (!ModelState.IsValid)
                    {
                        return View(model);
                    }

                    try
                    {
                        using var connection = _database.CreateConnection();

                        await connection.OpenAsync();

                        const string sql = @"
            SELECT
                u.UserID,
                u.FullName,
                u.Email,
                u.PasswordHash,
                u.AccountStatus,
                f.FreelancerID
            FROM dbo.Users u
            INNER JOIN dbo.Freelancers f
                ON u.UserID = f.UserID
            WHERE u.Email = @Email
              AND u.RoleID = @RoleID";

                        int userId;
                        int freelancerId;
                        string fullName;
                        string email;
                        string passwordHash;
                        string accountStatus;

                        using (var command = new SqlCommand(sql, connection))
                        {
                            command.Parameters.Add(
                                "@Email", SqlDbType.VarChar, 255)
                                .Value = model.Email.Trim();

                            command.Parameters.Add(
                                "@RoleID", SqlDbType.Int).Value = 1;

                            using var reader = await command.ExecuteReaderAsync();

                            if (!await reader.ReadAsync())
                            {
                                ModelState.AddModelError(
                                    "",
                                    "Email or password is incorrect.");

                                return View(model);
                            }

                            userId = reader.GetInt32(0);
                            fullName = reader.GetString(1);
                            email = reader.GetString(2);
                            passwordHash = reader.GetString(3);
                            accountStatus = reader.IsDBNull(4)
                                ? ""
                                : reader.GetString(4);
                            freelancerId = reader.GetInt32(5);
                        }

                        if (!string.Equals(
                            accountStatus, "Active",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            ModelState.AddModelError(
                                "",
                                "Your account is not active.");

                            return View(model);
                        }

                        // Verify the password using the same hasher
                        // used during freelancer registration.
                        var passwordHasher =
                            new PasswordHasher<FreelancerRegistrationViewModel>();

                        var registrationModel =
                            new FreelancerRegistrationViewModel
                            {
                                Email = email
                            };

                        var verificationResult =
                            passwordHasher.VerifyHashedPassword(
                                registrationModel,
                                passwordHash,
                                model.Password);

                        if (verificationResult ==
                            PasswordVerificationResult.Failed)
                        {
                            ModelState.AddModelError(
                                "",
                                "Email or password is incorrect.");

                            return View(model);
                        }

                        // Update old password hash if required
                        if (verificationResult ==
                            PasswordVerificationResult.SuccessRehashNeeded)
                        {
                            string newHash =
                                passwordHasher.HashPassword(
                                    registrationModel,
                                    model.Password);

                            using var updateCommand = new SqlCommand(
                                @"UPDATE dbo.Users
                  SET PasswordHash = @PasswordHash
                  WHERE UserID = @UserID",
                                connection);

                            updateCommand.Parameters.Add(
                                "@PasswordHash", SqlDbType.VarChar, 255)
                                .Value = newHash;

                            updateCommand.Parameters.Add(
                                "@UserID", SqlDbType.Int).Value = userId;

                            await updateCommand.ExecuteNonQueryAsync();
                        }

                        // Create authenticated user identity
                        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(ClaimTypes.Name, fullName),

            new Claim(ClaimTypes.Email, email),

            new Claim(ClaimTypes.Role, "Freelancer"),

            new Claim("FreelancerId",
                freelancerId.ToString())
        };

                        var identity = new ClaimsIdentity(
                            claims,
                            CookieAuthenticationDefaults.AuthenticationScheme);

                        var principal = new ClaimsPrincipal(identity);

                        await HttpContext.SignInAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            principal,
                            new AuthenticationProperties
                            {
                                IsPersistent = model.RememberMe
                            });

                        return RedirectToAction(nameof(Dashboard));
                    }
                    catch (SqlException ex)
                    {
                        _logger.LogError(ex, "Freelancer login database error.");

                        ModelState.AddModelError(
                            "",
                            "Unable to sign in right now. Please try again.");

                        return View(model);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unexpected freelancer login error.");

                        ModelState.AddModelError(
                            "",
                            "An unexpected error occurred.");

                        return View(model);
                    }
                }


                // FREELANCER DASHBOARD
                [Authorize(Roles = "Freelancer")]
                [HttpGet]
                public IActionResult Dashboard()
                {
                    return View();
                }


                // LOGOUT
                [Authorize]
                [HttpPost]
                [ValidateAntiForgeryToken]
                public async Task<IActionResult> Logout()
                {
                    await HttpContext.SignOutAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme);

                    return RedirectToAction(nameof(Login));
                }
            
        
    }
}
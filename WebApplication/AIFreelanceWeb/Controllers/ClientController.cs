using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AIFreelanceWeb.Controllers
{
    public class ClientController : Controller
    {
        private readonly DatabaseConnection _database;
        private readonly ILogger<ClientController> _logger;

        public ClientController(
            DatabaseConnection database,
            ILogger<ClientController> logger)
        {
            _database = database;
            _logger = logger;
        }

        // DISPLAY CLIENT REGISTRATION PAGE
        [HttpGet]
        public IActionResult Register()
        {
            return View(new ClientRegistrationViewModel());
        }


        // PROCESS CLIENT REGISTRATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(
            ClientRegistrationViewModel model)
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

                // CHECK DUPLICATE EMAIL
                using (var checkCommand = new SqlCommand(
                    @"SELECT COUNT(1)
                      FROM dbo.Users
                      WHERE Email = @Email",
                    connection))
                {
                    checkCommand.Parameters.Add(
                        "@Email", SqlDbType.VarChar, 255)
                        .Value = email;

                    int count = Convert.ToInt32(
                        checkCommand.ExecuteScalar());

                    if (count > 0)
                    {
                        ModelState.AddModelError(
                            "Email",
                            "This email is already registered.");

                        return View(model);
                    }
                }

                // GET CLIENT ROLE ID
                int roleId;

                using (var roleCommand = new SqlCommand(
                    @"SELECT RoleID
                      FROM dbo.Roles
                      WHERE RoleName = 'Client'",
                    connection))
                {
                    object? result = roleCommand.ExecuteScalar();

                    if (result == null || result == DBNull.Value)
                    {
                        ModelState.AddModelError(
                            "",
                            "Client role not found. Check the role seed script.");

                        return View(model);
                    }

                    roleId = Convert.ToInt32(result);
                }

                // START TRANSACTION
                transaction = connection.BeginTransaction();

                // HASH PASSWORD
                var passwordHasher =
                    new PasswordHasher<ClientRegistrationViewModel>();

                string passwordHash =
                    passwordHasher.HashPassword(
                        model,
                        model.Password);

                // INSERT INTO USERS TABLE
                int userId;

                using (var userCommand = new SqlCommand(
                    @"INSERT INTO dbo.Users
                      (RoleID, FullName, Email, PasswordHash)
                      OUTPUT INSERTED.UserID
                      VALUES
                      (@RoleID, @FullName, @Email, @PasswordHash)",
                    connection,
                    transaction))
                {
                    userCommand.Parameters.Add(
                        "@RoleID", SqlDbType.Int)
                        .Value = roleId;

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

                // INSERT INTO CLIENTS TABLE
                using (var clientCommand = new SqlCommand(
                    @"INSERT INTO dbo.Clients
                      (UserID, OrganizationName, ContactNumber)
                      VALUES
                      (@UserID, @OrganizationName, @ContactNumber)",
                    connection,
                    transaction))
                {
                    clientCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int)
                        .Value = userId;

                    clientCommand.Parameters.Add(
                        "@OrganizationName", SqlDbType.VarChar, 100)
                        .Value = model.OrganizationName.Trim();

                    clientCommand.Parameters.Add(
                        "@ContactNumber", SqlDbType.VarChar, 20)
                        .Value = model.ContactNumber.Trim();

                    clientCommand.ExecuteNonQuery();
                }

                // COMMIT TRANSACTION
                transaction.Commit();

                ViewBag.Message =
                    "Client registration completed successfully!";

                return View(new ClientRegistrationViewModel());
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
                        "Client registration rollback failed.");
                }

                _logger.LogError(
                    ex,
                    "Client registration database error.");

                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    ModelState.AddModelError(
                        "Email",
                        "This email is already registered.");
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
                        "Client registration rollback failed.");
                }

                _logger.LogError(
                    ex,
                    "Unexpected client registration error.");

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

        // DISPLAY CLIENT LOGIN PAGE
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] =
                Url.IsLocalUrl(returnUrl) ? returnUrl : null;

            return View(new ClientLoginViewModel());
        }


        // PROCESS CLIENT LOGIN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            ClientLoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] =
                Url.IsLocalUrl(returnUrl) ? returnUrl : null;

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
                c.ClientID
            FROM dbo.Users u
            INNER JOIN dbo.Clients c
                ON u.UserID = c.UserID
            INNER JOIN dbo.Roles r
                ON u.RoleID = r.RoleID
            WHERE u.Email = @Email
              AND r.RoleName = 'Client'";

                int userId;
                int clientId;
                string fullName;
                string email;
                string passwordHash;
                string accountStatus;

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.Add(
                        "@Email", SqlDbType.VarChar, 255)
                        .Value = model.Email.Trim();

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

                    clientId = reader.GetInt32(5);
                }

                // CHECK ACCOUNT STATUS
                if (!string.Equals(
                    accountStatus,
                    "Active",
                    StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(
                        "",
                        "Your account is not active.");

                    return View(model);
                }

                // VERIFY PASSWORD
                var passwordHasher =
                    new PasswordHasher<ClientRegistrationViewModel>();

                var registrationModel =
                    new ClientRegistrationViewModel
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

                // UPDATE PASSWORD HASH IF REQUIRED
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
                        "@UserID", SqlDbType.Int)
                        .Value = userId;

                    await updateCommand.ExecuteNonQueryAsync();
                }

                // CREATE CLIENT AUTHENTICATION CLAIMS
                var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(
                ClaimTypes.Name,
                fullName),

            new Claim(
                ClaimTypes.Email,
                email),

            new Claim(
                ClaimTypes.Role,
                "Client"),

            new Claim(
                "ClientId",
                clientId.ToString())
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

                if (Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl!);
                }

                return RedirectToAction(nameof(Dashboard));
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Client login database error.");

                ModelState.AddModelError(
                    "",
                    "Unable to sign in right now. Please try again.");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected client login error.");

                ModelState.AddModelError(
                    "",
                    "An unexpected error occurred.");

                return View(model);
            }
        }


        // CLIENT DASHBOARD
        [Authorize(Roles = "Client")]
        [HttpGet]
        public IActionResult Dashboard()
        {
            ViewBag.ClientName = User.Identity?.Name;

            return View();
        }


        // CLIENT LOGOUT
        [Authorize(Roles = "Client")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction(nameof(Login));
        }
    
    // DISPLAY CLIENT PROFILE

[Authorize(Roles = "Client")]
        [HttpGet]
        public IActionResult Profile()
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Unauthorized();
            }

            try
            {
                using var connection = _database.CreateConnection();

                connection.Open();

                string sql = @"
    SELECT
        FullName,
        Email,
        OrganizationName,
        ContactNumber
    FROM dbo.vw_ClientProfile
    WHERE UserID = @UserID";
                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add("@UserID", SqlDbType.Int)
                    .Value = userId;

                using var reader = command.ExecuteReader();

                if (!reader.Read())
                {
                    return NotFound("Client profile not found.");
                }

                var model = new ClientProfileViewModel
                {
                    FullName = reader.GetString(0),
                    Email = reader.GetString(1),

                    OrganizationName = reader.IsDBNull(2)
                        ? string.Empty
                        : reader.GetString(2),

                    ContactNumber = reader.IsDBNull(3)
                        ? string.Empty
                        : reader.GetString(3)
                };

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Unable to load client profile.");

                return Problem(
                    "Unable to load your profile. Please try again.");
            }
        }
        // UPDATE CLIENT PROFILE

        [Authorize(Roles = "Client")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(ClientProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Unauthorized();
            }

            try
            {
                using var connection = _database.CreateConnection();

                connection.Open();

                // CHECK WHETHER EMAIL IS ALREADY USED
                string checkSql = @"
            SELECT COUNT(1)
            FROM dbo.Users
            WHERE Email = @Email
            AND UserID <> @UserID";

                using (var checkCommand =
                    new SqlCommand(checkSql, connection))
                {
                    checkCommand.Parameters.Add(
                        "@Email", SqlDbType.VarChar, 255)
                        .Value = model.Email.Trim();

                    checkCommand.Parameters.Add(
                        "@UserID", SqlDbType.Int)
                        .Value = userId;

                    int existingEmail = Convert.ToInt32(
                        checkCommand.ExecuteScalar());

                    if (existingEmail > 0)
                    {
                        ModelState.AddModelError(
                            "Email",
                            "This email address is already in use.");

                        return View(model);
                    }
                }

                using var transaction = connection.BeginTransaction();

                try
                {
                    // UPDATE USERS TABLE
                    string userSql = @"
                UPDATE dbo.Users
                SET FullName = @FullName,
                    Email = @Email
                WHERE UserID = @UserID";

                    using (var userCommand =
                        new SqlCommand(userSql, connection, transaction))
                    {
                        userCommand.Parameters.Add(
                            "@FullName", SqlDbType.VarChar, 100)
                            .Value = model.FullName.Trim();

                        userCommand.Parameters.Add(
                            "@Email", SqlDbType.VarChar, 255)
                            .Value = model.Email.Trim();

                        userCommand.Parameters.Add(
                            "@UserID", SqlDbType.Int)
                            .Value = userId;

                        userCommand.ExecuteNonQuery();
                    }

                    // UPDATE CLIENTS TABLE
                    string clientSql = @"
                UPDATE dbo.Clients
                SET OrganizationName = @OrganizationName,
                    ContactNumber = @ContactNumber
                WHERE UserID = @UserID";

                    using (var clientCommand =
                        new SqlCommand(clientSql, connection, transaction))
                    {
                        clientCommand.Parameters.Add(
                            "@OrganizationName", SqlDbType.VarChar, 100)
                            .Value = model.OrganizationName.Trim();

                        clientCommand.Parameters.Add(
                            "@ContactNumber", SqlDbType.VarChar, 20)
                            .Value = model.ContactNumber.Trim();

                        clientCommand.Parameters.Add(
                            "@UserID", SqlDbType.Int)
                            .Value = userId;

                        int rowsAffected = clientCommand.ExecuteNonQuery();

                        if (rowsAffected == 0)
                        {
                            throw new InvalidOperationException(
                                "Client record not found.");
                        }
                    }

                    transaction.Commit();

                    TempData["SuccessMessage"] =
                        "Your profile has been updated successfully!";

                    return RedirectToAction(nameof(Profile));
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Client profile update failed.");

                ModelState.AddModelError(
                    "",
                    "Database error occurred while updating your profile.");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected client profile update error.");

                ModelState.AddModelError(
                    "",
                    "Unable to update your profile. Please try again.");

                return View(model);
            }
        }
        // DISPLAY AI SERVICES

        [Authorize(Roles = "Client")]
        [HttpGet]
        public IActionResult Services(string? search)
        {
            var services = new List<AIServiceViewModel>();

            try
            {
                using var connection = _database.CreateConnection();

                connection.Open();

                string sql = @"
            SELECT
                ServiceID,
                ServiceName,
                Description
            FROM dbo.AI_Services
            WHERE
                (@Search IS NULL
                OR ServiceName LIKE @Search
                OR Description LIKE @Search)
            ORDER BY ServiceName";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@Search", SqlDbType.VarChar, 255)
                    .Value = string.IsNullOrWhiteSpace(search)
                        ? DBNull.Value
                        : "%" + search.Trim() + "%";

                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    services.Add(new AIServiceViewModel
                    {
                        ServiceID = reader.GetInt32(0),
                        ServiceName = reader.GetString(1),

                        Description = reader.IsDBNull(2)
                            ? string.Empty
                            : reader.GetString(2)
                    });
                }

                ViewBag.Search = search;

                return View(services);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Unable to retrieve AI services.");

                ViewBag.ErrorMessage =
                    "Unable to load AI services. Please try again.";

                return View(services);
            }
        }


        // DISPLAY INDIVIDUAL SERVICE DETAILS

        [Authorize(Roles = "Client")]
        [HttpGet]
        public IActionResult ServiceDetails(int id)
        {
            try
            {
                using var connection = _database.CreateConnection();

                connection.Open();

                string sql = @"
            SELECT ServiceID, ServiceName, Description
            FROM dbo.AI_Services
            WHERE ServiceID = @ServiceID";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@ServiceID", SqlDbType.Int).Value = id;

                using var reader = command.ExecuteReader();

                if (!reader.Read())
                {
                    return NotFound("AI service not found.");
                }

                var model = new AIServiceViewModel
                {
                    ServiceID = reader.GetInt32(0),
                    ServiceName = reader.GetString(1),

                    Description = reader.IsDBNull(2)
                        ? string.Empty
                        : reader.GetString(2)
                };

                return View(model);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Unable to retrieve AI service details.");

                return Problem(
                    "Unable to load service details. Please try again.");
            }
        }
    }

}
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using System.Data;
using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;

namespace AIFreelanceWeb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly DatabaseConnection _db;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            DatabaseConnection db,
            ILogger<AdminController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // ADMIN LOGIN PAGE
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View(new AdminLoginViewModel());
        }

        // ADMIN LOGIN
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            AdminLoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using var connection = _db.CreateConnection();
                await connection.OpenAsync();

                string sql = @"
                    SELECT u.UserID, u.FullName,
                           u.Email, u.PasswordHash
                    FROM dbo.Users u
                    INNER JOIN dbo.Roles r
                        ON u.RoleID = r.RoleID
                    WHERE u.Email = @Email
                      AND r.RoleName = 'Admin'
                      AND u.AccountStatus = 'Active'";

                using var command =
                    new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@Email", SqlDbType.VarChar, 255)
                    .Value = model.Email.Trim();

                using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    ModelState.AddModelError("",
                        "Invalid admin credentials.");

                    return View(model);
                }

                int userId = reader.GetInt32(0);
                string fullName = reader.GetString(1);
                string email = reader.GetString(2);
                string passwordHash = reader.GetString(3);

                var hasher =
                    new PasswordHasher<AdminLoginViewModel>();

                var result = hasher.VerifyHashedPassword(
                    model, passwordHash, model.Password);

                if (result == PasswordVerificationResult.Failed)
                {
                    ModelState.AddModelError("",
                        "Invalid admin credentials.");

                    return View(model);
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier,
                        userId.ToString()),

                    new Claim(ClaimTypes.Name, fullName),

                    new Claim(ClaimTypes.Email, email),

                    new Claim(ClaimTypes.Role, "Admin")
                };

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults
                        .AuthenticationScheme);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults
                        .AuthenticationScheme,
                    new ClaimsPrincipal(identity));

                return RedirectToAction(nameof(Dashboard));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin login failed.");

                ModelState.AddModelError("",
                    "Unable to complete login.");

                return View(model);
            }
        }

        // ADMIN DASHBOARD
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var model = new AdminDashboardViewModel();

            try
            {
                using var connection = _db.CreateConnection();
                await connection.OpenAsync();

                using var command = new SqlCommand(
                    "dbo.usp_GetAdminDashboardSummary",
                    connection);

                command.CommandType =
                    CommandType.StoredProcedure;

                using var reader =
                    await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    model.TotalUsers =
                        Convert.ToInt32(reader["TotalUsers"]);

                    model.TotalClients =
                        Convert.ToInt32(reader["TotalClients"]);

                    model.TotalFreelancers =
                        Convert.ToInt32(reader["TotalFreelancers"]);

                    model.TotalProjects =
                        Convert.ToInt32(reader["TotalProjects"]);

                    model.TotalProposals =
                        Convert.ToInt32(reader["TotalProposals"]);

                    model.TotalAssignments =
                        Convert.ToInt32(reader["TotalAssignments"]);

                    model.TotalPayments =
                        Convert.ToInt32(reader["TotalPayments"]);

                    model.TotalReviews =
                        Convert.ToInt32(reader["TotalReviews"]);

                    model.TotalComplaints =
                        Convert.ToInt32(reader["TotalComplaints"]);

                    model.ActiveUsers =
                        Convert.ToInt32(reader["ActiveUsers"]);

                    model.OpenProjects =
                        Convert.ToInt32(reader["OpenProjects"]);

                    model.PendingProposals =
                        Convert.ToInt32(reader["PendingProposals"]);

                    model.PendingAssignments =
                        Convert.ToInt32(reader["PendingAssignments"]);

                    model.CompletedPayments =
                        Convert.ToInt32(reader["CompletedPayments"]);

                    model.PendingComplaints =
                        Convert.ToInt32(reader["PendingComplaints"]);

                    model.TotalCompletedPaymentAmount =
                        Convert.ToDecimal(
                            reader["TotalCompletedPaymentAmount"]);

                    model.TotalPendingPaymentAmount =
                        Convert.ToDecimal(
                            reader["TotalPendingPaymentAmount"]);

                    model.AverageReviewRating =
                        Convert.ToDecimal(
                            reader["AverageReviewRating"]);

                    model.ComplaintResolutionRate =
                        Convert.ToDecimal(
                            reader["ComplaintResolutionRate"]);
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Admin dashboard loading failed.");

                return Problem(
                    "Unable to load dashboard information.");
            }
        }
        // ADMIN USER MANAGEMENT
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Users()
        {
            var users = new List<AdminUserViewModel>();

            try
            {
                using var connection = _db.CreateConnection();

                await connection.OpenAsync();

                string sql = @"
            SELECT
                u.UserID,
                u.FullName,
                u.Email,
                r.RoleName,
                u.AccountStatus
            FROM dbo.Users u
            INNER JOIN dbo.Roles r
                ON u.RoleID = r.RoleID
            ORDER BY u.UserID DESC;";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    users.Add(new AdminUserViewModel
                    {
                        UserID = Convert.ToInt32(reader["UserID"]),
                        FullName = Convert.ToString(reader["FullName"]) ?? "",
                        Email = Convert.ToString(reader["Email"]) ?? "",
                        RoleName = Convert.ToString(reader["RoleName"]) ?? "",
                        AccountStatus = Convert.ToString(reader["AccountStatus"]) ?? ""
                    });
                }

                return View(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin user loading failed.");

                return Problem("Unable to load user information.");
            }
        }
        // ADMIN - UPDATE USER ACCOUNT STATUS
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserStatus(
            int userId, string status)
        {
            if (status != "Active" && status != "Inactive")
            {
                TempData["Error"] = "Invalid account status.";
                return RedirectToAction(nameof(Users));
            }

            try
            {
                using var connection = _db.CreateConnection();
                await connection.OpenAsync();

                string sql = @"
            UPDATE u
            SET u.AccountStatus = @Status
            FROM dbo.Users u
            INNER JOIN dbo.Roles r
                ON u.RoleID = r.RoleID
            WHERE u.UserID = @UserID
              AND r.RoleName IN ('Client', 'Freelancer')";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    "@Status", System.Data.SqlDbType.VarChar, 20
                ).Value = status;

                command.Parameters.Add(
                    "@UserID", System.Data.SqlDbType.Int
                ).Value = userId;

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    TempData["Success"] =
                        "User account status updated successfully.";
                }
                else
                {
                    TempData["Error"] =
                        "User not found or account cannot be modified.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "User status update failed.");

                TempData["Error"] =
                    "Unable to update user account status.";
            }

            return RedirectToAction(nameof(Users));
        }
        // ADMIN - COMPLAINT MANAGEMENT
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Complaints()
        {
            var complaints = new List<AdminComplaintViewModel>();

            try
            {
                using var connection = _db.CreateConnection();
                await connection.OpenAsync();

                string sql = @"
            SELECT
                c.ComplaintID,
                c.UserID,
                u.FullName,
                u.Email,
                r.RoleName,
                c.AssignmentID,
                p.Title AS ProjectTitle,
                c.Description,
                c.ComplaintDate,
                c.ComplaintStatus
            FROM dbo.Complaints c
            INNER JOIN dbo.Users u
                ON c.UserID = u.UserID
            INNER JOIN dbo.Roles r
                ON u.RoleID = r.RoleID
            INNER JOIN dbo.Assignments a
                ON c.AssignmentID = a.AssignmentID
            INNER JOIN dbo.Proposals pr
                ON a.ProposalID = pr.ProposalID
            INNER JOIN dbo.Projects p
                ON pr.ProjectID = p.ProjectID
            ORDER BY c.ComplaintDate DESC,
                     c.ComplaintID DESC";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    complaints.Add(new AdminComplaintViewModel
                    {
                        ComplaintID = Convert.ToInt32(
                            reader["ComplaintID"]),

                        UserID = Convert.ToInt32(
                            reader["UserID"]),

                        FullName = Convert.ToString(
                            reader["FullName"]) ?? "",

                        Email = Convert.ToString(
                            reader["Email"]) ?? "",

                        RoleName = Convert.ToString(
                            reader["RoleName"]) ?? "",

                        AssignmentID = Convert.ToInt32(
                            reader["AssignmentID"]),

                        ProjectTitle = Convert.ToString(
                            reader["ProjectTitle"]) ?? "",

                        Description = Convert.ToString(
                            reader["Description"]) ?? "",

                        ComplaintDate =
                            reader["ComplaintDate"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(
                                reader["ComplaintDate"]),

                        ComplaintStatus = Convert.ToString(
                            reader["ComplaintStatus"]) ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to retrieve complaints.");

                TempData["Error"] =
                    "Unable to load complaint records.";
            }

            return View(complaints);
        }
        // ADMIN - UPDATE COMPLAINT STATUS
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateComplaintStatus(
            int complaintId, string newStatus)
        {
            if (complaintId <= 0 ||
                (newStatus != "Under Review" && newStatus != "Resolved"))
            {
                TempData["Error"] = "Invalid complaint or status.";
                return RedirectToAction(nameof(Complaints));
            }

            try
            {
                using var connection = _db.CreateConnection();
                await connection.OpenAsync();

                string sql = @"
                    UPDATE dbo.Complaints
                    SET ComplaintStatus = @NewStatus
                    WHERE ComplaintID = @ComplaintID
                      AND (
                          (ComplaintStatus = 'Pending'
                           AND @NewStatus = 'Under Review')
                          OR
                          (ComplaintStatus = 'Under Review'
                           AND @NewStatus = 'Resolved')
                      );";

                using var command = new SqlCommand(sql, connection);

                command.Parameters.Add("@ComplaintID", SqlDbType.Int)
                    .Value = complaintId;

                command.Parameters.Add("@NewStatus", SqlDbType.VarChar, 20)
                    .Value = newStatus;

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    TempData["Success"] =
                        "Complaint status updated successfully.";
                }
                else
                {
                    TempData["Error"] =
                        "Complaint not found or invalid status transition.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Complaint status update failed.");
                TempData["Error"] = "Unable to update complaint status.";
            }

            return RedirectToAction(nameof(Complaints));
        }
        // ADMIN REPORTS AND ANALYTICS
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reports()
        {
            var model = new AdminReportViewModel();

            try
            {
                using var connection = _db.CreateConnection();
                await connection.OpenAsync();

                // Read platform statistics from stored procedure
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "dbo.usp_GetAdminDashboardSummary";

                    command.CommandType =
                        System.Data.CommandType.StoredProcedure;

                    using var reader = await command.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                    {
                        model.TotalUsers =
                            Convert.ToInt32(reader["TotalUsers"]);

                        model.ActiveUsers =
                            Convert.ToInt32(reader["ActiveUsers"]);

                        model.TotalClients =
                            Convert.ToInt32(reader["TotalClients"]);

                        model.TotalFreelancers =
                            Convert.ToInt32(reader["TotalFreelancers"]);

                        model.TotalProjects =
                            Convert.ToInt32(reader["TotalProjects"]);

                        model.OpenProjects =
                            Convert.ToInt32(reader["OpenProjects"]);

                        model.TotalProposals =
                            Convert.ToInt32(reader["TotalProposals"]);

                        model.PendingProposals =
                            Convert.ToInt32(reader["PendingProposals"]);

                        model.TotalAssignments =
                            Convert.ToInt32(reader["TotalAssignments"]);

                        model.PendingAssignments =
                            Convert.ToInt32(reader["PendingAssignments"]);

                        model.TotalPayments =
                            Convert.ToInt32(reader["TotalPayments"]);

                        model.CompletedPayments =
                            Convert.ToInt32(reader["CompletedPayments"]);

                        model.TotalReviews =
                            Convert.ToInt32(reader["TotalReviews"]);

                        model.TotalComplaints =
                            Convert.ToInt32(reader["TotalComplaints"]);

                        model.PendingComplaints =
                            Convert.ToInt32(reader["PendingComplaints"]);
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            "Dashboard summary returned no data.");
                    }
                }

                // Additional financial and complaint analytics
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                SELECT
                    (SELECT ISNULL(SUM(Amount), 0)
                     FROM dbo.Payments)
                        AS TotalPaymentAmount,

                    (SELECT ISNULL(SUM(Amount), 0)
                     FROM dbo.Payments
                     WHERE PaymentStatus = 'Completed')
                        AS CompletedPaymentAmount,

                    (SELECT ISNULL(
                        AVG(CAST(Rating AS DECIMAL(10,2))), 0)
                     FROM dbo.Reviews)
                        AS AverageRating,

                    (SELECT COUNT(*)
                     FROM dbo.Complaints
                     WHERE ComplaintStatus = 'Under Review')
                        AS UnderReviewComplaints,

                    (SELECT COUNT(*)
                     FROM dbo.Complaints
                     WHERE ComplaintStatus = 'Resolved')
                        AS ResolvedComplaints,

                    dbo.fn_GetComplaintResolutionRate()
                        AS ComplaintResolutionRate;
            ";

                    using var reader = await command.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                    {
                        model.TotalPaymentAmount =
                            Convert.ToDecimal(reader["TotalPaymentAmount"]);

                        model.CompletedPaymentAmount =
                            Convert.ToDecimal(reader["CompletedPaymentAmount"]);

                        model.AverageRating =
                            Convert.ToDecimal(reader["AverageRating"]);

                        model.UnderReviewComplaints =
                            Convert.ToInt32(reader["UnderReviewComplaints"]);

                        model.ResolvedComplaints =
                            Convert.ToInt32(reader["ResolvedComplaints"]);

                        model.ComplaintResolutionRate =
                            Convert.ToDecimal(reader["ComplaintResolutionRate"]);
                    }
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin reports loading failed.");

                TempData["Error"] = "Unable to load reports.";

                return RedirectToAction(nameof(Dashboard));
            }
        }
        // ADMIN LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme);

            return RedirectToAction(nameof(Login));
        }
    }
}
using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Claims;

namespace AIFreelanceWeb.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly DatabaseConnection _database;

        public PaymentController(DatabaseConnection database)
        {
            _database = database;
        }

        // ==========================================
        // 1. PAYMENT DASHBOARD
        // ==========================================

        [Authorize(Roles = "Client,Freelancer")]
        public IActionResult Index()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            var payments = new List<PaymentSummaryViewModel>();

            using var connection = _database.CreateConnection();
            connection.Open();

            string query = @"
                SELECT
                    a.AssignmentID,
                    pr.Title AS ProjectTitle,
                    a.AgreedAmount,
                    COALESCE(SUM(
                        CASE
                            WHEN py.PaymentStatus = 'Completed'
                            THEN py.Amount
                            ELSE 0
                        END
                    ), 0) AS TotalPaid,
                    a.AgreedAmount - COALESCE(SUM(
                        CASE
                            WHEN py.PaymentStatus = 'Completed'
                            THEN py.Amount
                            ELSE 0
                        END
                    ), 0) AS OutstandingBalance,
                    a.PaymentStatus
                FROM dbo.Assignments a
                INNER JOIN dbo.Proposals p
                    ON a.ProposalID = p.ProposalID
                INNER JOIN dbo.Projects pr
                    ON p.ProjectID = pr.ProjectID
                INNER JOIN dbo.Clients c
                    ON pr.ClientID = c.ClientID
                INNER JOIN dbo.Freelancers f
                    ON p.FreelancerID = f.FreelancerID
                LEFT JOIN dbo.Payments py
                    ON a.AssignmentID = py.AssignmentID
                WHERE c.UserID = @UserID
                   OR f.UserID = @UserID
                GROUP BY
                    a.AssignmentID,
                    pr.Title,
                    a.AgreedAmount,
                    a.PaymentStatus;";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@UserID", SqlDbType.Int).Value = userId;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                payments.Add(new PaymentSummaryViewModel
                {
                    AssignmentID = reader.GetInt32(0),
                    ProjectTitle = reader.GetString(1),
                    AgreedAmount = reader.IsDBNull(2)
                        ? 0m : reader.GetDecimal(2),
                    TotalPaid = reader.GetDecimal(3),
                    OutstandingBalance = reader.IsDBNull(4)
                        ? 0m : reader.GetDecimal(4),
                    PaymentStatus = reader.IsDBNull(5)
                        ? "Unknown" : reader.GetString(5)
                });
            }

            return View(payments);
        }

        // ==========================================
        // 2. DISPLAY PAYMENT FORM
        // ==========================================

        [HttpGet]
        [Authorize(Roles = "Client")]
        public IActionResult Create(int id)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            if (id <= 0)
            {
                return BadRequest();
            }

            using var connection = _database.CreateConnection();
            connection.Open();

            string query = @"
                SELECT COUNT(1)
                FROM dbo.Assignments a
                INNER JOIN dbo.Proposals p
                    ON a.ProposalID = p.ProposalID
                INNER JOIN dbo.Projects pr
                    ON p.ProjectID = pr.ProjectID
                INNER JOIN dbo.Clients c
                    ON pr.ClientID = c.ClientID
                WHERE a.AssignmentID = @AssignmentID
                AND c.UserID = @UserID;";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@AssignmentID", SqlDbType.Int).Value = id;

            command.Parameters.Add(
                "@UserID", SqlDbType.Int).Value = userId;

            int count = Convert.ToInt32(command.ExecuteScalar());

            if (count == 0)
            {
                return NotFound();
            }

            return View(new CreatePaymentViewModel
            {
                AssignmentID = id
            });
        }

        // ==========================================
        // 3. PROCESS PAYMENT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Client")]
        public IActionResult Create(CreatePaymentViewModel model)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string[] allowedMethods =
            {
                "Card",
                "Bank Transfer",
                "Digital Wallet"
            };

            if (!allowedMethods.Contains(model.PaymentMethod))
            {
                ModelState.AddModelError(
                    "PaymentMethod",
                    "Invalid payment method.");

                return View(model);
            }

            using var connection = _database.CreateConnection();
            connection.Open();

            using var transaction =
                connection.BeginTransaction(
                    IsolationLevel.Serializable);

            try
            {
                string balanceQuery = @"
                    SELECT
                        a.AgreedAmount,
                        COALESCE((
                            SELECT SUM(py.Amount)
                            FROM dbo.Payments py
                            WHERE py.AssignmentID = a.AssignmentID
                            AND py.PaymentStatus = 'Completed'
                        ), 0)
                    FROM dbo.Assignments a WITH (UPDLOCK, HOLDLOCK)
                    INNER JOIN dbo.Proposals p
                        ON a.ProposalID = p.ProposalID
                    INNER JOIN dbo.Projects pr
                        ON p.ProjectID = pr.ProjectID
                    INNER JOIN dbo.Clients c
                        ON pr.ClientID = c.ClientID
                    WHERE a.AssignmentID = @AssignmentID
                    AND c.UserID = @UserID;";

                decimal agreedAmount;
                decimal totalPaid;

                using (var command = new SqlCommand(
                    balanceQuery, connection, transaction))
                {
                    command.Parameters.Add(
                        "@AssignmentID", SqlDbType.Int).Value =
                        model.AssignmentID;

                    command.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value = userId;

                    using var reader = command.ExecuteReader();

                    if (!reader.Read())
                    {
                        return NotFound();
                    }

                    if (reader.IsDBNull(0))
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "Agreed amount is unavailable.");

                        return View(model);
                    }

                    agreedAmount = reader.GetDecimal(0);
                    totalPaid = reader.GetDecimal(1);
                }

                decimal outstanding = agreedAmount - totalPaid;

                if (model.Amount <= 0 ||
                    decimal.Round(model.Amount, 2) != model.Amount ||
                    model.Amount > outstanding)
                {
                    ModelState.AddModelError(
                        "Amount",
                        "Enter a valid amount within the outstanding balance.");

                    return View(model);
                }

                string insertQuery = @"
                    INSERT INTO dbo.Payments
                    (
                        AssignmentID,
                        Amount,
                        PaymentDate,
                        PaymentMethod,
                        PaymentStatus,
                        TransactionReference
                    )
                    VALUES
                    (
                        @AssignmentID,
                        @Amount,
                        GETDATE(),
                        @PaymentMethod,
                        'Completed',
                        @TransactionReference
                    );";

                using var insertCommand = new SqlCommand(
                    insertQuery, connection, transaction);

                insertCommand.Parameters.Add(
                    "@AssignmentID", SqlDbType.Int).Value =
                    model.AssignmentID;

                var amountParameter = insertCommand.Parameters.Add(
                    "@Amount", SqlDbType.Decimal);

                amountParameter.Precision = 12;
                amountParameter.Scale = 2;
                amountParameter.Value = model.Amount;

                insertCommand.Parameters.Add(
                    "@PaymentMethod", SqlDbType.VarChar, 20).Value =
                    model.PaymentMethod;

                insertCommand.Parameters.Add(
                    "@TransactionReference",
                    SqlDbType.VarChar, 100).Value =
                    "PAY-" + Guid.NewGuid().ToString("N");

                insertCommand.ExecuteNonQuery();

                transaction.Commit();

                TempData["SuccessMessage"] =
                    "Payment completed successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                Console.WriteLine(ex.ToString());

                ModelState.AddModelError(
                    string.Empty,
                    "Payment could not be processed. Please try again.");

                return View(model);
            }
        }

        // ==========================================
        // 4. PAYMENT HISTORY
        // ==========================================

        [HttpGet]
        [Authorize(Roles = "Client,Freelancer")]
        public IActionResult History(int id)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            if (id <= 0)
            {
                return BadRequest();
            }

            using var connection = _database.CreateConnection();
            connection.Open();

            string query = @"
                SELECT
                    py.PaymentID,
                    py.AssignmentID,
                    py.Amount,
                    py.PaymentDate,
                    py.PaymentMethod,
                    py.PaymentStatus,
                    py.TransactionReference
                FROM dbo.Payments py
                INNER JOIN dbo.Assignments a
                    ON py.AssignmentID = a.AssignmentID
                INNER JOIN dbo.Proposals p
                    ON a.ProposalID = p.ProposalID
                INNER JOIN dbo.Projects pr
                    ON p.ProjectID = pr.ProjectID
                INNER JOIN dbo.Clients c
                    ON pr.ClientID = c.ClientID
                INNER JOIN dbo.Freelancers f
                    ON p.FreelancerID = f.FreelancerID
                WHERE a.AssignmentID = @AssignmentID
                AND (c.UserID = @UserID OR f.UserID = @UserID)
                ORDER BY py.PaymentDate DESC;";

            using var command = new SqlCommand(query, connection);

            command.Parameters.Add(
                "@AssignmentID", SqlDbType.Int).Value = id;

            command.Parameters.Add(
                "@UserID", SqlDbType.Int).Value = userId;

            var payments = new List<PaymentViewModel>();

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                payments.Add(new PaymentViewModel
                {
                    PaymentID = reader.GetInt32(0),
                    AssignmentID = reader.GetInt32(1),
                    Amount = reader.IsDBNull(2)
                        ? 0m : reader.GetDecimal(2),
                    PaymentDate = reader.IsDBNull(3)
                        ? DateTime.MinValue : reader.GetDateTime(3),
                    PaymentMethod = reader.IsDBNull(4)
                        ? "" : reader.GetString(4),
                    PaymentStatus = reader.IsDBNull(5)
                        ? "Unknown" : reader.GetString(5),
                    TransactionReference = reader.IsDBNull(6)
                        ? "" : reader.GetString(6)
                });
            }

            return View(payments);
        }
    }
}
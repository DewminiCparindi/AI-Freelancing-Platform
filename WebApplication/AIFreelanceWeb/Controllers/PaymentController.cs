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
                var payment = new PaymentSummaryViewModel
                {
                    AssignmentID = reader.GetInt32(0),
                    ProjectTitle = reader.GetString(1),
                    AgreedAmount = reader.IsDBNull(2) ? 0m : reader.GetDecimal(2),
                    TotalPaid = reader.GetDecimal(3),
                    OutstandingBalance = reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                    PaymentStatus = reader.IsDBNull(5) ? "Unknown" : reader.GetString(5)
                };

                payments.Add(payment);
            }

            return View(payments);

        }
        [HttpGet]
        [Authorize(Roles = "Client")]
        public IActionResult Create(int id)
        {
            if (id <= 0)
            {
                return BadRequest();
            }

            var model = new CreatePaymentViewModel
            {
                AssignmentID = id
            };

            return View(model);
        }
    }

}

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
    public class ReviewController : Controller
    {
        private readonly DatabaseConnection _database;

        public ReviewController(DatabaseConnection database)
        {
            _database = database;
        }

        // ==========================================
        // 1. REVIEW HISTORY AND AVERAGE RATING
        // ==========================================

        [HttpGet]
        [Authorize(Roles = "Client,Freelancer")]
        public IActionResult Index()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            var reviews = new List<ReviewViewModel>();

            using var connection = _database.CreateConnection();
            connection.Open();

            string query = @"
                SELECT
                    r.ReviewID,
                    r.AssignmentID,
                    pr.Title,
                    reviewer.FullName,
                    freelancer.FullName,
                    r.Rating,
                    r.Comment,
                    r.ReviewDate,
                    dbo.fn_GetAverageFreelancerRating(
                        f.FreelancerID)
                FROM dbo.Reviews r
                INNER JOIN dbo.Assignments a
                    ON r.AssignmentID = a.AssignmentID
                INNER JOIN dbo.Proposals p
                    ON a.ProposalID = p.ProposalID
                INNER JOIN dbo.Projects pr
                    ON p.ProjectID = pr.ProjectID
                INNER JOIN dbo.Clients c
                    ON pr.ClientID = c.ClientID
                    AND r.ReviewerID = c.UserID
                INNER JOIN dbo.Freelancers f
                    ON p.FreelancerID = f.FreelancerID
                    AND r.RevieweeID = f.UserID
                INNER JOIN dbo.Users reviewer
                    ON r.ReviewerID = reviewer.UserID
                INNER JOIN dbo.Users freelancer
                    ON r.RevieweeID = freelancer.UserID
                WHERE r.ReviewerID = @UserID
                   OR r.RevieweeID = @UserID
                ORDER BY r.ReviewDate DESC;";

            using var command = new SqlCommand(
                query, connection);

            command.Parameters.Add(
                "@UserID", SqlDbType.Int).Value = userId;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                reviews.Add(new ReviewViewModel
                {
                    ReviewID = reader.GetInt32(0),
                    AssignmentID = reader.GetInt32(1),
                    ProjectTitle = reader.GetString(2),
                    ReviewerName = reader.GetString(3),
                    FreelancerName = reader.GetString(4),
                    Rating = reader.GetInt32(5),
                    Comment = reader.IsDBNull(6)
                        ? null : reader.GetString(6),
                    ReviewDate = reader.IsDBNull(7)
                        ? null : reader.GetDateTime(7),
                    AverageRating = reader.IsDBNull(8)
                        ? null : reader.GetDecimal(8)
                });
            }

            return View(reviews);
        }

        // ==========================================
        // 2. DISPLAY REVIEW FORM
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
                SELECT pr.Title, u.FullName
                FROM dbo.Assignments a
                INNER JOIN dbo.Proposals p
                    ON a.ProposalID = p.ProposalID
                INNER JOIN dbo.Projects pr
                    ON p.ProjectID = pr.ProjectID
                INNER JOIN dbo.Clients c
                    ON pr.ClientID = c.ClientID
                INNER JOIN dbo.Freelancers f
                    ON p.FreelancerID = f.FreelancerID
                INNER JOIN dbo.Users u
                    ON f.UserID = u.UserID
                WHERE a.AssignmentID = @AssignmentID
                AND c.UserID = @UserID
                AND a.AssignmentStatus = 'Completed'
                AND NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.Reviews r
                    WHERE r.AssignmentID = a.AssignmentID
                    AND r.ReviewerID = c.UserID
                    AND r.RevieweeID = f.UserID
                );";

            using var command = new SqlCommand(
                query, connection);

            command.Parameters.Add(
                "@AssignmentID", SqlDbType.Int).Value = id;

            command.Parameters.Add(
                "@UserID", SqlDbType.Int).Value = userId;

            using var reader = command.ExecuteReader();

            if (!reader.Read())
            {
                TempData["ErrorMessage"] =
                    "Assignment unavailable or already reviewed.";

                return RedirectToAction(nameof(Index));
            }

            return View(new CreateReviewViewModel
            {
                AssignmentID = id,
                ProjectTitle = reader.GetString(0),
                FreelancerName = reader.GetString(1)
            });
        }

        // ==========================================
        // 3. SUBMIT REVIEW
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Client")]
        public IActionResult Create(
            CreateReviewViewModel model)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            using var connection = _database.CreateConnection();
            connection.Open();

            using var transaction =
                connection.BeginTransaction(
                    IsolationLevel.Serializable);

            try
            {
                string query = @"
                    SELECT
                        f.UserID,
                        pr.Title,
                        u.FullName
                    FROM dbo.Assignments a
                        WITH (UPDLOCK, HOLDLOCK)
                    INNER JOIN dbo.Proposals p
                        ON a.ProposalID = p.ProposalID
                    INNER JOIN dbo.Projects pr
                        ON p.ProjectID = pr.ProjectID
                    INNER JOIN dbo.Clients c
                        ON pr.ClientID = c.ClientID
                    INNER JOIN dbo.Freelancers f
                        ON p.FreelancerID = f.FreelancerID
                    INNER JOIN dbo.Users u
                        ON f.UserID = u.UserID
                    WHERE a.AssignmentID = @AssignmentID
                    AND c.UserID = @UserID
                    AND a.AssignmentStatus = 'Completed';";

                int freelancerUserId;

                using (var command = new SqlCommand(
                    query, connection, transaction))
                {
                    command.Parameters.Add(
                        "@AssignmentID", SqlDbType.Int).Value =
                        model.AssignmentID;

                    command.Parameters.Add(
                        "@UserID", SqlDbType.Int).Value =
                        userId;

                    using var reader = command.ExecuteReader();

                    if (!reader.Read())
                    {
                        return NotFound();
                    }

                    freelancerUserId = reader.GetInt32(0);
                    model.ProjectTitle = reader.GetString(1);
                    model.FreelancerName = reader.GetString(2);
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                string duplicateQuery = @"
                    SELECT COUNT(1)
                    FROM dbo.Reviews
                    WHERE AssignmentID = @AssignmentID
                    AND ReviewerID = @ReviewerID
                    AND RevieweeID = @RevieweeID;";

                using (var duplicateCommand = new SqlCommand(
                    duplicateQuery, connection, transaction))
                {
                    duplicateCommand.Parameters.Add(
                        "@AssignmentID", SqlDbType.Int).Value =
                        model.AssignmentID;

                    duplicateCommand.Parameters.Add(
                        "@ReviewerID", SqlDbType.Int).Value =
                        userId;

                    duplicateCommand.Parameters.Add(
                        "@RevieweeID", SqlDbType.Int).Value =
                        freelancerUserId;

                    int count = Convert.ToInt32(
                        duplicateCommand.ExecuteScalar());

                    if (count > 0)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "You have already reviewed this assignment.");

                        return View(model);
                    }
                }

                string insertQuery = @"
                    INSERT INTO dbo.Reviews
                    (
                        AssignmentID,
                        ReviewerID,
                        RevieweeID,
                        Rating,
                        Comment,
                        ReviewDate
                    )
                    VALUES
                    (
                        @AssignmentID,
                        @ReviewerID,
                        @RevieweeID,
                        @Rating,
                        @Comment,
                        GETDATE()
                    );";

                using var insertCommand = new SqlCommand(
                    insertQuery, connection, transaction);

                insertCommand.Parameters.Add(
                    "@AssignmentID", SqlDbType.Int).Value =
                    model.AssignmentID;

                insertCommand.Parameters.Add(
                    "@ReviewerID", SqlDbType.Int).Value =
                    userId;

                insertCommand.Parameters.Add(
                    "@RevieweeID", SqlDbType.Int).Value =
                    freelancerUserId;

                insertCommand.Parameters.Add(
                    "@Rating", SqlDbType.Int).Value =
                    model.Rating;

                insertCommand.Parameters.Add(
                    "@Comment", SqlDbType.VarChar, 1000).Value =
                    (object?)model.Comment ?? DBNull.Value;

                insertCommand.ExecuteNonQuery();

                transaction.Commit();

                TempData["SuccessMessage"] =
                    "Review submitted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                Console.WriteLine(ex.ToString());

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to submit review. Please try again.");

                return View(model);
            }
        }
    }
}
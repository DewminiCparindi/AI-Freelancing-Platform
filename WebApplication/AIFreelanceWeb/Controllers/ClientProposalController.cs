using AIFreelanceWeb.Data;
using AIFreelanceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AIFreelanceWeb.Controllers
{
    [Authorize(Roles = "Client")]
    public class ClientProposalController : Controller
    {
        private readonly DatabaseConnection _databaseConnection;
        private readonly ILogger<ClientProposalController> _logger;

        public ClientProposalController(
            DatabaseConnection databaseConnection,
            ILogger<ClientProposalController> logger)
        {
            _databaseConnection = databaseConnection;
            _logger = logger;
        }

        // Display proposals received for the logged-in client's projects
        public async Task<IActionResult> ReceivedProposals()
        {
            var proposals = new List<ProposalListItemViewModel>();

            var clientIdValue = User.FindFirst("ClientId")?.Value;

            if (!int.TryParse(clientIdValue, out int clientId)
                || clientId <= 0)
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
                        INNER JOIN Clients c
                            ON pr.ClientID = c.ClientID
                        INNER JOIN Freelancers f
                            ON p.FreelancerID = f.FreelancerID
                        INNER JOIN Users u
                            ON f.UserID = u.UserID
                        WHERE c.ClientID = @ClientID
                        ORDER BY p.SubmittedDate DESC";

                    using (SqlCommand command =
                        new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@ClientID",
                            System.Data.SqlDbType.Int).Value = clientId;

                        using (SqlDataReader reader =
                            await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                proposals.Add(
                                    new ProposalListItemViewModel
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
                    "Error loading received proposals.");

                TempData["ErrorMessage"] =
                    "Unable to load received proposals. Please try again.";

                return View(proposals);
            }
        }

        // Accept a proposal and automatically create an assignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int proposalId)
        {
            var clientIdValue = User.FindFirst("ClientId")?.Value;

            if (!int.TryParse(clientIdValue, out int clientId)
                || clientId <= 0)
            {
                return Forbid();
            }

            if (proposalId <= 0)
            {
                return BadRequest();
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
                            // Check proposal ownership and lock the project
                            string checkQuery = @"
                        SELECT
                            p.ProjectID,
                            p.ProposedAmount
                        FROM Proposals p WITH (UPDLOCK, HOLDLOCK)
                        INNER JOIN Projects pr WITH (UPDLOCK, HOLDLOCK)
                            ON p.ProjectID = pr.ProjectID
                        WHERE p.ProposalID = @ProposalID
                        AND pr.ClientID = @ClientID
                        AND p.ProposalStatus = 'Pending'";

                            int projectId;
                            object proposedAmount;

                            using (SqlCommand checkCommand =
                                new SqlCommand(
                                    checkQuery,
                                    connection,
                                    transaction))
                            {
                                checkCommand.Parameters.Add(
                                    "@ProposalID",
                                    System.Data.SqlDbType.Int).Value = proposalId;

                                checkCommand.Parameters.Add(
                                    "@ClientID",
                                    System.Data.SqlDbType.Int).Value = clientId;

                                using (SqlDataReader reader =
                                    await checkCommand.ExecuteReaderAsync())
                                {
                                    if (!await reader.ReadAsync())
                                    {
                                        await reader.DisposeAsync();
                                        await transaction.RollbackAsync();

                                        TempData["ErrorMessage"] =
                                            "Proposal not found or it is no longer pending.";

                                        return RedirectToAction(
                                            nameof(ReceivedProposals));
                                    }

                                    projectId = reader.GetInt32(0);

                                    proposedAmount = reader.IsDBNull(1)
                                        ? DBNull.Value
                                        : reader.GetDecimal(1);
                                }
                            }

                            // Check whether another proposal has already been accepted
                            string acceptedQuery = @"
                        SELECT COUNT(*)
                        FROM Proposals
                        WHERE ProjectID = @ProjectID
                        AND ProposalStatus = 'Accepted'";

                            using (SqlCommand acceptedCommand =
                                new SqlCommand(
                                    acceptedQuery,
                                    connection,
                                    transaction))
                            {
                                acceptedCommand.Parameters.Add(
                                    "@ProjectID",
                                    System.Data.SqlDbType.Int).Value = projectId;

                                object? acceptedResult =
     await acceptedCommand.ExecuteScalarAsync();

                                int acceptedCount =
                                    acceptedResult == null || acceptedResult == DBNull.Value
                                        ? 0
                                        : Convert.ToInt32(acceptedResult);

                                if (acceptedCount > 0)
                                {
                                    await transaction.RollbackAsync();

                                    TempData["ErrorMessage"] =
                                        "Another proposal has already been accepted for this project.";

                                    return RedirectToAction(
                                        nameof(ReceivedProposals));
                                }
                            }

                            // Accept the selected proposal
                            string updateSelectedQuery = @"
                        UPDATE Proposals
                        SET ProposalStatus = 'Accepted'
                        WHERE ProposalID = @ProposalID
                        AND ProposalStatus = 'Pending'";

                            using (SqlCommand updateCommand =
                                new SqlCommand(
                                    updateSelectedQuery,
                                    connection,
                                    transaction))
                            {
                                updateCommand.Parameters.Add(
                                    "@ProposalID",
                                    System.Data.SqlDbType.Int).Value = proposalId;

                                int updatedRows =
                                    await updateCommand.ExecuteNonQueryAsync();

                                if (updatedRows != 1)
                                {
                                    throw new InvalidOperationException(
                                        "The proposal could not be accepted.");
                                }
                            }

                            // Reject all other pending proposals for the same project
                            string rejectOthersQuery = @"
                        UPDATE Proposals
                        SET ProposalStatus = 'Rejected'
                        WHERE ProjectID = @ProjectID
                        AND ProposalID <> @ProposalID
                        AND ProposalStatus = 'Pending'";

                            using (SqlCommand rejectCommand =
                                new SqlCommand(
                                    rejectOthersQuery,
                                    connection,
                                    transaction))
                            {
                                rejectCommand.Parameters.Add(
                                    "@ProjectID",
                                    System.Data.SqlDbType.Int).Value = projectId;

                                rejectCommand.Parameters.Add(
                                    "@ProposalID",
                                    System.Data.SqlDbType.Int).Value = proposalId;

                                await rejectCommand.ExecuteNonQueryAsync();
                            }

                            // Create an assignment for the accepted proposal
                            string insertAssignmentQuery = @"
                        INSERT INTO Assignments
                        (
                            ProposalID,
                            AgreedAmount,
                            AssignmentStatus,
                            PaymentStatus
                        )
                        VALUES
                        (
                            @ProposalID,
                            @AgreedAmount,
                            'Pending',
                            'Pending'
                        )";

                            using (SqlCommand assignmentCommand =
                                new SqlCommand(
                                    insertAssignmentQuery,
                                    connection,
                                    transaction))
                            {
                                assignmentCommand.Parameters.Add(
                                    "@ProposalID",
                                    System.Data.SqlDbType.Int).Value = proposalId;

                                var amountParameter =
                                    assignmentCommand.Parameters.Add(
                                        "@AgreedAmount",
                                        System.Data.SqlDbType.Decimal);

                                amountParameter.Precision = 12;
                                amountParameter.Scale = 2;
                                amountParameter.Value = proposedAmount;

                                await assignmentCommand.ExecuteNonQueryAsync();
                            }

                            await transaction.CommitAsync();

                            TempData["SuccessMessage"] =
                                "Proposal accepted and assignment created successfully.";

                            return RedirectToAction(
                                nameof(ReceivedProposals));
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
                    "Error accepting proposal.");

                TempData["ErrorMessage"] =
                    "Unable to accept the proposal. Please try again.";

                return RedirectToAction(nameof(ReceivedProposals));
            }

        }

        // Reject a proposal submitted for the logged-in client's project
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int proposalId)
        {
            var clientIdValue = User.FindFirst("ClientId")?.Value;

            if (!int.TryParse(clientIdValue, out int clientId)
                || clientId <= 0)
            {
                return Forbid();
            }

            if (proposalId <= 0)
            {
                return BadRequest();
            }

            try
            {
                using (SqlConnection connection =
                    _databaseConnection.CreateConnection())
                {
                    await connection.OpenAsync();

                    string query = @"
                UPDATE Proposals
                SET ProposalStatus = 'Rejected'
                FROM Proposals p
                INNER JOIN Projects pr
                    ON p.ProjectID = pr.ProjectID
                WHERE p.ProposalID = @ProposalID
                AND pr.ClientID = @ClientID
                AND p.ProposalStatus = 'Pending'";

                    using (SqlCommand command =
                        new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@ProposalID",
                            System.Data.SqlDbType.Int).Value = proposalId;

                        command.Parameters.Add(
                            "@ClientID",
                            System.Data.SqlDbType.Int).Value = clientId;

                        int affectedRows = await command.ExecuteNonQueryAsync();

                        if (affectedRows == 1)
                        {
                            TempData["SuccessMessage"] =
                                "Proposal rejected successfully.";
                        }
                        else
                        {
                            TempData["ErrorMessage"] =
                                "Proposal not found or it is no longer pending.";
                        }
                    }
                }

                return RedirectToAction(nameof(ReceivedProposals));
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Error rejecting proposal.");

                TempData["ErrorMessage"] =
                    "Unable to reject the proposal. Please try again.";

                return RedirectToAction(nameof(ReceivedProposals));
            }
        }
    }
}
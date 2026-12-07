USE AIFreelanceDB;
GO

CREATE OR ALTER TRIGGER dbo.trg_PreventMultipleAcceptedProposals
ON dbo.Proposals
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT ProjectID
        FROM dbo.Proposals
        WHERE ProposalStatus = 'Accepted'
        GROUP BY ProjectID
        HAVING COUNT(*) > 1
    )
    BEGIN
        RAISERROR(
            'A project can have only one accepted proposal.',
            16,
            1
        );

        ROLLBACK TRANSACTION;
        RETURN;
    END;
END;
GO
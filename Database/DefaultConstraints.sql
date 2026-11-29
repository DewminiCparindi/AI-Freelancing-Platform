USE AIFreelanceDB;


ALTER TABLE Users
ADD CONSTRAINT DF_Users_AccountStatus
DEFAULT 'Active' FOR AccountStatus;


ALTER TABLE Projects
ADD CONSTRAINT DF_Projects_ProjectStatus
DEFAULT 'Open' FOR ProjectStatus;



ALTER TABLE Proposals
ADD CONSTRAINT DF_Proposals_ProposalStatus
DEFAULT 'Pending' FOR ProposalStatus;



ALTER TABLE Complaints
ADD CONSTRAINT DF_Complaints_ComplaintStatus
DEFAULT 'Pending' FOR ComplaintStatus;


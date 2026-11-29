USE AIFreelanceDB;


ALTER TABLE Freelancers
ADD CONSTRAINT CK_Freelancers_HourlyRate
CHECK (HourlyRate >= 0);


ALTER TABLE Freelancers
ADD CONSTRAINT CK_Freelancers_ExperienceYears
CHECK (ExperienceYears >= 0);


ALTER TABLE Projects
ADD CONSTRAINT CK_Projects_Budget
CHECK (Budget >= 0);



ALTER TABLE Proposals
ADD CONSTRAINT CK_Proposals_ProposedAmount
CHECK (ProposedAmount >= 0);


ALTER TABLE Assignmets
ADD CONSTRAINT CK_Assignments_AgreedAmount
CHECK (AgreedAmount >= 0);


ALTER TABLE Payments
ADD CONSTRAINT CK_Payments_Amount
CHECK (Amount >= 0);


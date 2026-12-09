USE master;
GO

IF DB_ID('AIFreelanceDB') IS NULL
BEGIN
    CREATE DATABASE AIFreelanceDB;
END;
GO

USE AIFreelanceDB;
GO

CREATE TABLE Roles(
    RoleID INT IDENTITY(1,1) PRIMARY KEY,
    RoleName VARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE Skills(
   SkillID INT IDENTITY (1,1) PRIMARY KEY,
   SkillName VARCHAR(100) NOT NULL UNIQUE,
   Description VARCHAR(255)
);

CREATE TABLE AI_Services(
    ServiceID INT IDENTITY(1,1) PRIMARY KEY,
    ServiceName VARCHAR(100) NOT NULL,
    Description VARCHAR(255)
);

CREATE TABLE Users(
   UserID INT IDENTITY(1,1) PRIMARY KEY,
   RoleID INT NOT NULL,
   FullName VARCHAR(100) NOT NULL,
   Email VARCHAR(255) NOT NULL UNIQUE,
   PasswordHash VARCHAR(255) NOT NULL,
   AccountStatus VARCHAR(20),

   CONSTRAINT FK_Users_Roles
       FOREIGN KEY(RoleID)REFERENCES Roles(RoleID)
);

CREATE TABLE Freelancers(
   FreelancerID INT IDENTITY(1,1)PRIMARY KEY,
   UserID INT NOT NULL UNIQUE,
   Biography VARCHAR(500),
   HourlyRate DECIMAL(10,2),
   ExperienceYears INT,

   CONSTRAINT FK_Freelancers_Users
       FOREIGN KEY(UserID)REFERENCES Users(UserID)
);

CREATE TABLE Clients(
   ClientID INT IDENTITY(1,1)PRIMARY KEY,
   UserID INT NOT NULL UNIQUE,
   OrganizationName VARCHAR(100),
   ContactNumber VARCHAR(20),

   CONSTRAINT FK_Clients_Users
       FOREIGN KEY(UserID) REFERENCES Users(UserID)
);

CREATE TABLE Freelancer_Skills(
   FreelancerID INT NOT NULL,
   SkillID INT NOT NULL,
   ProficiencyLevel VARCHAR(50),

   CONSTRAINT PK_Freelancer_Skills
       PRIMARY KEY(FreelancerID,SkillID),
   
   CONSTRAINT FK_Freelancer_Skills_Freelancers
       FOREIGN KEY (FreelancerID) REFERENCES Freelancers(FreelancerID),

   CONSTRAINT FK_Freelancer_Skills_Skills
        FOREIGN KEY (SkillID) REFERENCES Skills(SkillID)
);

CREATE TABLE Freelancer_Services(
  FreelancerID INT NOT NULL,
  ServiceID INT NOT NULL,
  ServicePrice DECIMAL(10,2),

  CONSTRAINT PK_Freelancer_Services
     PRIMARY KEY(FreelancerID,ServiceID),

  CONSTRAINT FK_Freelancer_Freelancers
     FOREIGN KEY(FreelancerID)REFERENCES Freelancers(FreelancerID),

  CONSTRAINT FK_Freelancer_Services_AI_Services
     FOREIGN KEY(ServiceID)REFERENCES AI_Services(ServiceID)
);

CREATE TABLE Projects(
    ProjectID INT IDENTITY(1,1) PRIMARY KEY,
    ClientID INT NOT NULL,
    Title VARCHAR(255) NOT NULL,
    Description VARCHAR(1000),
    Budget DECIMAL(12,2),
    PostedDate DATE,
    Deadline DATE,
    ProjectStatus VARCHAR(20),

    CONSTRAINT FK_Projects_Clients
       FOREIGN KEY (ClientID) REFERENCES Clients(ClientID)
);

CREATE TABLE Project_Requirements(
   RequirementID INT IDENTITY(1,1) PRIMARY KEY,
   ProjectID INT NOT NULL,
   SkillID INT NOT NULL,
   Description VARCHAR(255),

   CONSTRAINT FK_Project_Requirements_Projects
       FOREIGN KEY (ProjectID) REFERENCES Projects(ProjectID),
   
   CONSTRAINT FK_Project_Requirements_Skills
       FOREIGN KEY (SkillID) REFERENCES Skills(SkillID)
);

CREATE TABLE Proposals (
    ProposalID INT IDENTITY(1,1) PRIMARY KEY,
    ProjectID INT NOT NULL,
    FreelancerID INT NOT NULL,
    ProposedAmount DECIMAL(12,2),
    ProposalDescription VARCHAR(1000),
    SubmittedDate DATE,
    ProposalStatus VARCHAR(20),
    
    CONSTRAINT FK_Proposals_Projects
        FOREIGN KEY (ProjectID) REFERENCES Projects(ProjectID),

    CONSTRAINT FK_Proposals_Freelancers
        FOREIGN KEY (FreelancerID) REFERENCES Freelancers(FreelancerID)
);

CREATE TABLE Assignments(
   AssignmentID INT IDENTITY(1,1) PRIMARY KEY,
   ProposalID INT NOT NULL UNIQUE,
   AgreedAmount DECIMAL(12,2),
   StartDate DATE,
   EndDate DATE,
   AssignmentStatus VARCHAR(20),
   PaymentStatus VARCHAR(20),

   CONSTRAINT FK_Assignment_Proposals
      FOREIGN KEY(ProposalID)REFERENCES Proposals(ProposalID)
);

CREATE TABLE Payments(
    PaymentID INT IDENTITY(1,1) PRIMARY KEY,
    AssignmentID INT NOT NULL,
    Amount DECIMAL(12,2),
    PaymentDate DATETIME,
    PaymentMethod VARCHAR(20),
    PaymentStatus VARCHAR(20),
    TransactionReference VARCHAR(100),

    CONSTRAINT FK_Payments_Assignments
       FOREIGN KEY (AssignmentID) REFERENCES Assignments(AssignmentID)
);

CREATE TABLE Reviews(
    ReviewID INT IDENTITY(1,1) PRIMARY KEY,
    AssignmentID INT NOT NULL,
    ReviewerID INT NOT NULL,
    RevieweeID INT NOT NULL,
    Rating INT NOT NULL,
    Comment VARCHAR(1000),
    ReviewDate DATETIME,

    CONSTRAINT FK_Reviews_Assignments
        FOREIGN KEY (AssignmentID) REFERENCES Assignments(AssignmentID),

    CONSTRAINT FK_Reviews_Reviewer
        FOREIGN KEY (ReviewerID) REFERENCES Users(UserID),

    CONSTRAINT FK_Reviews_Reviewee
        FOREIGN KEY (RevieweeID) REFERENCES Users(UserID)
);

CREATE TABLE Complaints(
    ComplaintID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT NOT NULL,
    AssignmentID INT NOT NULL,
    Description VARCHAR(1000),
    ComplaintDate DATETIME,
    ComplaintStatus VARCHAR(20),

    CONSTRAINT FK_Complaints_Users
        FOREIGN KEY (UserID) REFERENCES Users(UserID),

    CONSTRAINT FK_Complaints_Assignments
        FOREIGN KEY (AssignmentID) REFERENCES Assignments(AssignmentID)
);


-- CHECK Constraints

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


ALTER TABLE Assignments
ADD CONSTRAINT CK_Assignments_AgreedAmount
CHECK (AgreedAmount >= 0);


ALTER TABLE Payments
ADD CONSTRAINT CK_Payments_Amount
CHECK (Amount >= 0);

ALTER TABLE Reviews
ADD CONSTRAINT CK_Reviews_Rating
CHECK (Rating BETWEEN 1 AND 5);

ALTER TABLE Reviews
ADD CONSTRAINT CK_Reviews_SelfReview
CHECK (ReviewerID <> RevieweeID);


ALTER TABLE Freelancer_Services
ADD CONSTRAINT CK_Freelancer_Services_ServicePrice
CHECK (ServicePrice >= 0);


ALTER TABLE Projects
ADD CONSTRAINT CK_Projects_Dates
CHECK (Deadline >= PostedDate);


ALTER TABLE Assignments
ADD CONSTRAINT CK_Assignments_Dates
CHECK (EndDate >= StartDate);


-- DEFAULT Constraints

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

ALTER TABLE Assignments
ADD CONSTRAINT DF_Assignments_AssignmentStatus
DEFAULT 'Pending' FOR AssignmentStatus;


ALTER TABLE Assignments
ADD CONSTRAINT DF_Assignments_PaymentStatus
DEFAULT 'Pending' FOR PaymentStatus;


ALTER TABLE Payments
ADD CONSTRAINT DF_Payments_PaymentStatus
DEFAULT 'Pending' FOR PaymentStatus;


ALTER TABLE Projects
ADD CONSTRAINT DF_Projects_PostedDate
DEFAULT GETDATE() FOR PostedDate;


ALTER TABLE Proposals
ADD CONSTRAINT DF_Proposals_SubmittedDate
DEFAULT GETDATE() FOR SubmittedDate;


ALTER TABLE Reviews
ADD CONSTRAINT DF_Reviews_ReviewDate
DEFAULT GETDATE() FOR ReviewDate;


ALTER TABLE Complaints
ADD CONSTRAINT DF_Complaints_ComplaintDate
DEFAULT GETDATE() FOR ComplaintDate;
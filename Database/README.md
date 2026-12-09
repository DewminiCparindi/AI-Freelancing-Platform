# Database Setup – AI Freelancing Platform

## Database Information

- Database Name: AIFreelanceDB
- DBMS: Microsoft SQL Server
- Management Tool: SQL Server Management Studio (SSMS)
- Project: PUSL2019 – Information Management and Retrieval
- Group: 75

## 1. Database Installation

Open SQL Server Management Studio and connect to your SQL Server instance.

For a new installation, execute the following SQL scripts in the specified order.

### Phase 1 – Database Schema and Initial Data

1. `00_CommonDatabase.sql`
2. `00_RoleSeed.sql`
3. `01_FreelancerSkillsSeed.sql`

These scripts create the database, tables, relationships, constraints, user roles and initial skills.

### Phase 2 – Database Programmability Objects

4. `02_FreelancerProfileView.sql`
5. `03_ClientProfileView.sql`
6. `03_Project_Management.sql`
7. `04_Proposal_Assignment.sql`
8. `05_Payment_Review.sql`
9. `06_Admin_Reporting.sql`

These scripts implement the two views, two stored procedures, two triggers and two user-defined functions.

### Phase 3 – Sample Data

10. `05_FreelancerSampleData.sql`
11. `04_ClientSampleData.sql`
12. `Member_3_Sample_Data.sql`
13. `04_Proposal_Assignment_Sample_Data.sql`
14. `05_Payment_Review_Sample_Data.sql`
15. `06_Admin_Reporting_Sample_Data.sql`

Execute the sample data scripts in this order to satisfy foreign key relationships and module dependencies.

## 2. Database Testing

The following scripts are provided for testing individual database modules:

- `03_Project_Management_Test.sql`
- `04_Proposal_Assignment_Test.sql`
- `05_Payment_Review_Test.sql`

These are testing scripts and are not required for normal application installation.

Review the execution results and confirm that temporary test records are rolled back.

## 3. Database Objects

| Object Type | Object Name |
|---|---|
| View | vw_FreelancerProfile |
| View | vw_ClientProfile |
| Stored Procedure | usp_CreateProject |
| Stored Procedure | usp_GetAdminDashboardSummary |
| Trigger | trg_PreventMultipleAcceptedProposals |
| Trigger | trg_UpdateAssignmentPaymentStatus |
| Function | fn_GetAverageFreelancerRating |
| Function | fn_GetComplaintResolutionRate |

## 4. Application Connection

Configure the application's `AIFreelanceDb` connection string using your local SQL Server instance and the AIFreelanceDB database.

The application uses ASP.NET Core MVC and Microsoft SQL Server.

## 5. Testing Evidence

Database and application testing evidence is available in:

- `Documentation/Evidence/`
- `Documentation/Evidence/Final_Integration_Testing/`

## 6. Important Notes

- Execute the installation scripts in the specified order.
- Check for SQL execution errors before proceeding to the next script.
- Do not rerun the common database creation script against an existing working database.
- Do not delete an existing database without creating a backup.
- Payment functionality simulates payment transactions and does not connect to a real payment gateway.
- The installation sequence is based on module dependencies. A complete clean installation has not yet been independently verified.
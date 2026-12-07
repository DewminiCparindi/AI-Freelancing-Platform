# Member 5 – Payment and Review Management

## 1. Project Information

- **Module:** PUSL2019 – Information Management and Retrieval
- **Group:** 75
- **Project:** AI Projects and Services Freelancing Platform
- **Contributor:** K.P. Dewmini Chamodya Parindi
- **Role:** Member 5 – Payment and Review Management

## 2. Introduction

The Payment and Review Management module manages financial transactions between clients and freelancers and supports the evaluation of freelancer performance through client reviews and ratings.

The module integrates database-level automation with an ASP.NET Core MVC web application to improve data consistency, transaction management, security and user experience.

## 3. Individual Responsibilities

The responsibilities assigned to Member 5 include:

- Payment management.
- Payment history retrieval.
- Partial and full payment processing.
- Automatic assignment payment status updates.
- Client review submission.
- Freelancer rating calculation.
- SQL trigger implementation.
- User-defined function implementation.
- Website development and testing.
- Integration with other group members' modules.

## 4. Technologies Used

| Technology | Purpose |
|---|---|
| Microsoft SQL Server | Relational database management |
| SQL Server Management Studio | Database development and testing |
| Transact-SQL | Queries, triggers and functions |
| C# | Application logic |
| ASP.NET Core MVC | Web application development |
| Razor Views | User interface development |
| Microsoft.Data.SqlClient | Database connectivity |
| Visual Studio | Application development |
| Git and GitHub | Version control and collaboration |

## 5. Database Implementation

### 5.1 Payments Table

The Payments table stores financial transactions associated with project assignments.

| Attribute | Purpose |
|---|---|
| PaymentID | Unique payment identifier |
| AssignmentID | References the associated assignment |
| Amount | Payment amount |
| PaymentDate | Date and time of payment |
| PaymentMethod | Selected payment method |
| PaymentStatus | Current transaction status |
| TransactionReference | Transaction reference identifier |

Each assignment can have multiple payment records, supporting partial and full payments.

### 5.2 Reviews Table

The Reviews table stores feedback submitted by users regarding completed assignments.

| Attribute | Purpose |
|---|---|
| ReviewID | Unique review identifier |
| AssignmentID | References the associated assignment |
| ReviewerID | Identifies the user submitting the review |
| RevieweeID | Identifies the user receiving the review |
| Rating | Numerical rating between 1 and 5 |
| Comment | Written feedback |
| ReviewDate | Date and time of submission |

The implemented client review workflow allows clients to evaluate freelancers associated with their completed assignments.

### 5.3 Database Relationships

- Assignments to Payments: One-to-many.
- Assignments to Reviews: One-to-many.
- Users to Reviews through ReviewerID: One-to-many.
- Users to Reviews through RevieweeID: One-to-many.

Primary keys, foreign keys and validation constraints support referential integrity and data consistency.

## 6. SQL Trigger Implementation

### 6.1 Trigger Name

`dbo.trg_UpdateAssignmentPaymentStatus`

### 6.2 Purpose

The trigger automatically recalculates the payment status of an assignment whenever payment records are inserted, updated or deleted.

This reduces the need for manual payment status updates and improves consistency between the Payments and Assignments tables.

### 6.3 Trigger Type

AFTER INSERT, UPDATE, DELETE trigger on the Payments table.

### 6.4 Implementation Logic

1. Identify affected assignments using the inserted and deleted logical tables.
2. Calculate the total amount of completed payments for each affected assignment.
3. Compare the total completed payment amount with the agreed assignment amount.
4. Update the assignment payment status accordingly.

Pending and failed payment transactions are excluded from the completed payment total.

The implementation uses set-based SQL operations to support statements affecting multiple payment records.

### 6.5 Benefits

- Automatic payment status synchronization.
- Reduced manual data entry.
- Improved database consistency.
- Support for partial payments.
- Support for payment updates and deletions.
- Centralized payment status logic.

## 7. User-Defined Function Implementation

### 7.1 Function Name

`dbo.fn_GetAverageFreelancerRating`

### 7.2 Purpose

The function calculates the average rating received by a specified freelancer from valid client reviews.

### 7.3 Input and Return Value

- Input parameter: FreelancerID.
- Return type: DECIMAL(4,2).

### 7.4 Implementation Logic

The function joins the Reviews, Freelancers, Assignments, Proposals, Projects and Clients tables.

It verifies that:

- The reviewee is the freelancer associated with the assignment.
- The reviewer is the client associated with the relevant project.
- The review belongs to a valid assignment relationship.

The average rating is calculated using the AVG aggregate function.

If no valid reviews exist, the function returns NULL.

### 7.5 Benefits

- Reusable rating calculation.
- Improved consistency in freelancer ratings.
- Exclusion of unrelated reviews.
- Exclusion of reverse-direction reviews from the freelancer rating calculation.
- Support for performance evaluation.

## 8. Web Application Implementation

### 8.1 Payment Dashboard

The payment dashboard displays assignment-related financial information, including:

- Assignment identifier.
- Project title.
- Agreed payment amount.
- Total completed payments.
- Outstanding balance.
- Current payment status.
- Available payment and review actions.

Clients and freelancers can access payment information associated with their own assignments.

### 8.2 Payment Processing

Clients can submit payments against their assignments using the available demonstration payment methods.

The application validates the payment amount and checks the outstanding balance before inserting a payment record.

After a successful payment, the database trigger automatically recalculates the assignment payment status.

The payment implementation is a simulated academic payment workflow and does not process real financial transactions.

### 8.3 Payment History

The payment history interface displays previous transactions associated with an assignment, including payment amounts, dates, methods, statuses and transaction references.

Ownership validation restricts users from accessing unrelated assignment payment records.

### 8.4 Review Submission

Clients can submit a review for an eligible completed assignment.

The review interface supports:

- Ratings from 1 to 5.
- Optional written comments.
- Assignment and freelancer identification.
- Input validation.
- Duplicate review prevention.

The application verifies the relationship between the client, assignment and freelancer before accepting a review.

### 8.5 Review and Rating Display

The review interface displays relevant client feedback and freelancer ratings.

The SQL user-defined function calculates the average freelancer rating, supporting consistent rating information across the application.

## 9. Security and Validation

The following security and validation mechanisms were incorporated into the module:

| Mechanism | Purpose |
|---|---|
| Authentication | Restricts functionality to authenticated users |
| Role-based authorization | Restricts payment and review submission to clients |
| Ownership validation | Prevents access to unrelated assignment records |
| Parameterized SQL queries | Reduces SQL injection risks |
| Anti-forgery tokens | Protects form submissions against CSRF |
| Amount validation | Prevents invalid and excessive payment amounts |
| Rating validation | Restricts ratings to values between 1 and 5 |
| Duplicate review validation | Prevents repeated reviews for the same eligible assignment |
| Database transactions | Supports consistent financial and review operations |
| Foreign key constraints | Maintains referential integrity |

Serializable transactions and appropriate locking are used in the payment and review submission workflows to reduce concurrency-related consistency risks.

## 10. Testing and Validation

### 10.1 SQL Trigger Testing

| Test ID | Test Scenario | Expected Result |
|---|---|---|
| TC-P01 | Insert pending payment | Completed payment total remains unchanged |
| TC-P02 | Insert failed payment | Completed payment total remains unchanged |
| TC-P03 | Insert partial completed payment | Assignment reflects partial payment |
| TC-P04 | Complete outstanding payment | Assignment reflects full payment |
| TC-P05 | Update completed payment | Assignment payment status is recalculated |
| TC-P06 | Delete completed payment | Assignment payment status is recalculated |
| TC-P07 | Insert multiple completed payments | Combined completed amount is calculated |

These scenarios were covered during individual SQL trigger development and testing.

### 10.2 User-Defined Function Testing

| Test ID | Test Scenario | Expected Result |
|---|---|---|
| TC-R01 | Freelancer without reviews | NULL |
| TC-R02 | Single rating of 5 | 5.00 |
| TC-R03 | Ratings of 5 and 4 | 4.50 |
| TC-R04 | Ratings of 5, 4 and 5 | 4.67 |
| TC-R05 | Reverse-direction review | Excluded |
| TC-R06 | Nonexistent freelancer | NULL |
| TC-R07 | Unrelated client review | Excluded |

The SQL test scripts were developed to verify valid rating calculations and the exclusion of unrelated reviews.

### 10.3 Website Testing

| Test ID | Test Scenario | Expected Result |
|---|---|---|
| TC-W01 | Open payment dashboard | Relevant assignments displayed |
| TC-W02 | Submit partial payment | Outstanding balance reduced |
| TC-W03 | Submit excessive payment | Payment rejected |
| TC-W04 | Submit remaining payment | Assignment fully paid |
| TC-W05 | View payment history | Previous transactions displayed |
| TC-W06 | Submit valid review | Review saved successfully |
| TC-W07 | Attempt duplicate review | Duplicate submission prevented |
| TC-W08 | Display average rating | Correct rating displayed |
| TC-W09 | Open payment and review navigation | Relevant pages accessible |

Individual website testing was performed during development. Final test results and supporting screenshots should be cross-checked against the available evidence before submission.

### 10.4 Final Integration Testing

Final integration testing with the complete Proposal and Assignment Management module remains to be completed.

## 11. Permanent Sample Data

Permanent sample data will be prepared for the following tables:

| Table | Target Records |
|---|---:|
| Payments | At least 10 |
| Reviews | At least 10 |

The sample records depend on valid client, freelancer, project, proposal and assignment records.

The final sample data script will be executed after the required parent records become available.

**Status:** Pending final sample data integration.

## 12. Critical Evaluation

### 12.1 Strengths

- Automated payment status updates improve database consistency.
- The rating function centralizes reusable calculation logic.
- Partial payments provide flexibility in assignment payment management.
- Parameterized queries and authorization improve application security.
- Transactions support reliable database operations.
- Modular MVC development improves maintainability.
- Integration with other modules supports a connected freelancing workflow.

### 12.2 Limitations

- Payment processing is simulated and does not integrate with a real payment gateway.
- Automated refunds and payment disputes are not implemented within this module.
- The trigger responds to payment record changes but does not independently recalculate status when the agreed assignment amount changes.
- Duplicate review prevention is implemented at the application level rather than through a dedicated database uniqueness constraint.
- High-concurrency and large-scale performance testing have not been completed.
- Final integration testing and permanent sample data verification remain outstanding.

### 12.3 Future Improvements

- Integration with a secure external payment gateway.
- Automated payment notifications.
- Refund and dispute management.
- Downloadable payment receipts.
- Additional database-level review integrity constraints.
- Payment reconciliation and auditing.
- Comprehensive concurrency and performance testing.

## 13. Individual Contribution and Version Control

Development was carried out using the `payment-review` branch.

The contribution was submitted through Pull Request #7 and integrated into the shared application.

### Main SQL Files

- `Database/05_Payment_Review.sql`
- `Database/05_Payment_Review_Test.sql`
- `Database/05_Payment_Review_Sample_Data.sql`

### Controllers

- `PaymentController.cs`
- `ReviewController.cs`

### Models

- `PaymentViewModel.cs`
- `PaymentSummaryViewModel.cs`
- `CreatePaymentViewModel.cs`
- `CreateReviewViewModel.cs`
- `ReviewViewModel.cs`

### Views

- `Views/Payment/Index.cshtml`
- `Views/Payment/Create.cshtml`
- `Views/Payment/History.cshtml`
- `Views/Review/Index.cshtml`
- `Views/Review/Create.cshtml`

### Supporting Contributions

- Integration of payment and review navigation.
- Database and website testing.
- Coordination of shared module integration.
- Review of group member pull requests.
- Resolution of shared application merge conflicts.

### Evidence Location

`Documentation/Evidence/Member_5/`

### GitHub Repository

https://github.com/DewminiCparindi/AI-Freelancing-Platform

### Individual Pull Request

https://github.com/DewminiCparindi/AI-Freelancing-Platform/pull/7

## 14. Conclusion

The Payment and Review Management module provides functionality for managing assignment payments, retrieving transaction histories, submitting client reviews and calculating freelancer ratings.

The SQL trigger and user-defined function demonstrate database automation and reusable information retrieval. Integration with the ASP.NET Core MVC application provides accessible interfaces for clients and freelancers.

The module contributes to the overall functionality, reliability and usability of the AI Projects and Services Freelancing Platform.

Final permanent sample data insertion, evidence completion and full system integration testing remain necessary before the final coursework submission.

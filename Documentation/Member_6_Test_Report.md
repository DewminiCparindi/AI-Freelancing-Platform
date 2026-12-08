# Member 6 -- Admin, Reporting and Analytics Test Report

**Tester:** Heshani Kumarathunga\
**Test dates:** 6--7 December 2026\
**Branch:** `admin-reporting`\

## Environment

-   **Framework:** ASP.NET Core MVC, .NET 10
-   **Database server:** SQL Server Express (`.\SQLEXPRESS`)
-   **Database:** `AIFreelanceDB`
-   **Browser:** Chrome
-   **Application URLs:** `https://localhost:51474` /
    `http://localhost:51475`
-   **Evidence folder:** `Documentation/Evidence/Member_6/` (proposed
    repository path)

## Scope

Testing covered database setup, dashboard stored procedure, complaint
resolution function, sample data, admin authentication, user status
management, complaint status updates, reporting and role-based access
restrictions.

## Test Results

Evidence numbers refer to the numbered screenshots in the accompanying
evidence folder.

  ----------------------------------------------------------------------------
  Test           Expected       Observed result  Status         Evidence
                 result                                         
  -------------- -------------- ---------------- -------------- --------------
  Create         Database and   Database and     Pass           01--02
  database and   15 tables      table list                      
  tables         exist          displayed                       

  Add complaint  Default        SQL command      Pass           03
  date default   constraint     completed                       
                 created                                        

  Verify         Constraints    62 constraints   Pass --        04
  database       are listed     reported         inventory      
  constraints                                                   

  Create         Procedure is   Creation and     Pass --        05--06
  dashboard      created        expanded         creation       
  procedure                     implementation                  
                                shown                           

  Execute        Summary        Summary result   Pass           07
  dashboard      returns data   displayed                       
  procedure                                                     

  Create         Function is    Function         Pass --        08
  resolution     created        implementation   creation       
  function                      shown                           

  Execute        Resolution     SQL results      Pass           09
  function and   result is      displayed                       
  summary        returned                                       

  Insert         Ten sample     Complaint        Pass           10--11
  complaint      complaints     records and                     
  sample data    available      relationships                   
                                displayed                       

  Rerun sample   No duplicate   Rerun returned   Pass           12
  data script    test records   zero inserted                   
                                rows                            

  Open admin     Login form     Admin login page Pass -- UI     13
  login          displayed      displayed                       

  Sign in and    Admin          Dashboard        Pass           14
  view dashboard dashboard      metrics                         
                 accessible     displayed                       

  View users     Users and      User list with   Pass           15
                 roles          status and                      
                 displayed      actions                         
                                displayed                       

  Deactivate     Account        Inactive status  Pass           16
  freelancer     becomes        and success                     
                 inactive       message                         
                                displayed                       

  Verify         Stored status  SQL query        Pass           17
  deactivation   is Inactive    confirms                        
  in database                   Inactive                        

  Reactivate     Account        Active status    Pass -- UI     18
  freelancer     becomes Active and success                     
                                message                         
                                displayed                       

  View           Complaint list Ten complaints   Pass           19--20
  complaints     and counts     and available                   
                 displayed      actions shown                   

  Update         Status changes Success message  Pass -- UI     21--22
  complaint      to Under       and updated                     
  status         Review         status shown                    

  Resolve        Status changes Success message; Pass -- UI     23
  complaint      to Resolved    5 resolved, 3                   
                                under review, 2                 
                                pending                         

  View reports   Complaint      40% resolution   Pass           24
                 metrics and    rate shown                      
                 rate displayed before final                    
                                update                          

  Signed-out     Redirect to    Admin login with Pass -- GET    25
  admin access   admin login    return URL                      
                                displayed                       

  Freelancer     Admin access   Authenticated    Pass -- GET    26--27
  accesses admin blocked        workspace then                  
  URL                           home redirect                   

  Client         Admin access   Authenticated    Pass -- GET    28--29
  accesses admin blocked        workspace then                  
  URL                           home redirect                   

  Build          Build succeeds Successful build Pass -- build  30
  application                   displayed                       
  ----------------------------------------------------------------------------

## Submission Test Procedure

The complaint-status submission test used complaint `41`:

1.  Sign in as an administrator.
2.  Open Complaint Management.
3.  Locate the pending test complaint.
4.  Submit the Under Review status update.
5.  Submit the Resolved status update.
6.  Check the success message and updated complaint counts.

The application displayed a successful update and the final overview
showed five resolved complaints. Direct database verification of the
final complaint update was not captured (evidence 21--23).

## Limitations and Outstanding Tests

The following checks are not established by the completed evidence and
must not be reported as passed:

-   Nonzero payment totals and average review ratings.
-   Revocation of existing authenticated sessions after account
    deactivation.
-   Unauthorized POST requests, anti-forgery bypass and invalid status
    submissions.
-   Successful login after reactivation and direct database verification
    of the final complaint update.
-   Final GitHub push, pull request and evidence commit.

## Test Data and Cleanup

-   Ten test complaints were inserted; a rerun inserted no duplicates.
-   The test freelancer was reactivated through the admin interface.
-   Complaint `41` was left Resolved; the final UI showed 2 Pending, 3
    Under Review and 5 Resolved.
-   Test accounts and related records were retained; removal and
    credential rotation are not verified.

## Conclusion

The observed tests support the main admin dashboard, user management,
complaint management, reporting and the specific GET access restrictions
listed above. Testing remains incomplete for the outstanding cases.
Successful builds and UI screenshots alone do not establish every
server-side restriction.

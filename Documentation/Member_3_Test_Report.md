# Member 3 — Project Management Test Report

Tester: Sulani Nethumila
Test date: 7 December 2026
Branch: project-management
Latest evidence commit: 10c1b4f

## Environment

- ASP.NET Core MVC, .NET 10
- SQL Server LocalDB
- Database: AIFreelanceDB
- Browser: Google Chrome
- Application: http://localhost:5080
- Evidence folder: Documentation/Evidence/Member_3/

## Scope

Testing covered project management, project requirements,
input validation, ownership restrictions, client navigation,
login return URLs, search, status filtering and restrictions
on closed projects.

## Test Results

Evidence numbers below refer to the numbered screenshots
in the evidence folder.

| Test | Expected result | Observed result | Status | Evidence |
|---|---|---|---|---|
| Create a valid project | Project is saved successfully | Project created and displayed | Pass | 05 |
| Add a requirement | Requirement appears on the project | Requirement displayed | Pass | 06 |
| Edit a requirement | Updated requirement is displayed | Changes displayed | Pass | 07 |
| Delete a requirement | Selected requirement is removed | Requirement removed | Pass | 08 |
| Edit a project | Updated project values are saved | Budget changed to 30,000.00 | Pass | 09 |
| Review project deletion | Confirmation page shows project information | Confirmation displayed | Pass | 10 |
| Cancel project deletion | Project remains available | Project retained | Pass | 11 |
| Enter a negative budget | Browser prevents submission | Browser validation displayed | Pass — browser validation | 12 |
| Leave the title empty | Browser prevents submission | Required-field validation displayed | Pass — browser validation | 13 |
| Enter a past deadline | Browser prevents submission | Date validation displayed | Pass — browser validation | 14 |
| Another client opens project details | Access is blocked | Not-found response displayed | Pass — GET request | 15 |
| Another client opens project edit | Access is blocked | Not-found response displayed | Pass — GET request | 16 |
| Another client opens project deletion | Access is blocked | Not-found response displayed | Pass — GET request | 17 |
| Delete an open project with a requirement and no proposals | Project and its requirement are removed | Success message displayed; database queries returned no matching rows | Pass | 18–20 |
| Client navigation | Client sees appropriate navigation and can open My Projects | Client navigation displayed correctly | Pass | 21 |
| Signed-out access to My Projects | Redirect to Client Login with a return URL | Correct login page and return URL displayed | Pass | 22 |
| Login with a My Projects return URL | Return to My Projects after successful login | My Projects displayed after the login test | Pass | 23 |
| Search for a matching title | Matching project is displayed | Customer search returned the test project | Pass | 24 |
| Search for unmatched text | No matching projects message appears | No matching projects displayed | Pass | 25 |
| Clear filters | Unfiltered project list returns | Project list restored | Pass | 26 |
| Filter by Open status | Open project is displayed | Open project displayed | Pass — matching result | 27 |
| Combine unmatched text with Open status | No projects are returned | No matching projects displayed | Pass | 28 |
| View a closed project | Editing controls are hidden | Project and requirement editing controls hidden | Pass — UI | 29 |
| Open edit URL for a closed project | Editing is blocked | Restriction message displayed | Pass — GET request | 30 |
| Open add-requirement URL for a closed project | Adding is blocked | Restriction message displayed | Pass — GET request | 31 |
| Open deletion page for a closed project | Deletion confirmation is unavailable | Restriction message shown; no Delete button | Pass — GET/UI | 32 |
| Open edit-requirement URL for a closed project | Editing is blocked | Restriction message displayed | Pass — GET request | 33 |
| Open delete-requirement page for a closed project | Deletion confirmation is unavailable | Restriction message shown; no Delete button | Pass — GET/UI | 34 |
| Submit a requirement edit after the project closes | Submission is rejected and stored data remains unchanged | Restriction message displayed; description remained NULL | Pass — manual submission test | 35–36 |

## Submission Test Procedure

The requirement-edit submission test used project 9 and
requirement 3:

1. Temporarily set the test project to Open.
2. Open the requirement edit form.
3. Enter "Closed project submission test" as the description.
4. Set the project to Closed before saving.
5. Submit the existing form without refreshing.
6. Check the stored requirement description.

The application displayed a restriction message. A database
query confirmed that the description remained NULL.

## Limitations and Outstanding Tests

The following checks are not established by the completed
tests and must not be reported as passed:

- Server validation when browser validation is bypassed.
- Cross-client POST requests attempting to modify data.
- Closed-project POST restrictions for project editing,
  requirement creation, requirement deletion and project deletion.
- Blocking deletion of an open project that has proposals.
- Status filtering against a dataset containing different statuses.
- Rejecting an external login return URL.
- Concurrent changes during update or deletion operations.

The Open-status filter test demonstrated a matching result.
It did not demonstrate exclusion of projects with other statuses.

Closed was used as a temporary test value. These tests do not
define or approve the complete project-status workflow.

## Test Data and Cleanup

- Project 7 was retained as the main test project.
- Project 8 and its requirement were deleted; their absence
  was verified in the database.
- Project 9 was used for status-restriction testing.
- Requirement 3 remained present with a NULL description.
- Project 9 was restored to Open and verified in the database after testing. Evidence: 37_Test_Project_Status_Restored.png.

## Conclusion

The observed tests support the main project and requirement
operations, client navigation, basic search/filter behaviour,
and the specific access restrictions listed above.

Testing remains incomplete for the outstanding cases.
Successful builds and browser screenshots alone do not
establish that every server-side restriction is enforced.
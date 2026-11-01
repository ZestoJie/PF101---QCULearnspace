# PF101 Project Audit Report

**Scope and verification:** Read-only source audit of the single WPF project and its included files. No files were modified during the audit, and no database operations were executed. The solution **build succeeded**. No automated tests were found. Database operations, runtime navigation, and visual behavior were **not runtime-tested**; source findings below should not be read as proof that those paths work against a live database.

## A. Project Overview

- **Technology:** Visual Basic .NET WPF targeting `net10.0-windows`; MySQL access through `MySql.Data` 26.7.0.
- **Structure:** 17 window XAML/code-behind pairs, plus application startup/resources and shared authentication, session, and connection code.
- **Application flow:** Startup opens `LoginWindow`; login routes `admin` to `AdminWindow`, `instructor` to `FacultyWindow`, and other roles to `MainWindow`.
- **Architecture:** Most data access and business operations are implemented in window code-behind. No distinct Business Logic or Data Access layers, repositories, validators, or test project were found.
- **Database support files:** No schema/migration SQL or database configuration file was found among the project files. Thus, table/column compatibility and foreign-key constraints could not be independently confirmed.
- **Overall status:** Some authentication, dashboard, course, submission, and reservation paths contain live SQL. Several other screens use sample data or display success without persisting changes.

## B. Feature Inventory

| Feature | Location | Status | Findings |
|---|---|---|---|
| Login and role routing | `LoginWindow.xaml.vb`, `Auth.vb` | Implemented in source; database/runtime unverified | Authenticates active users and routes `admin` and `instructor` roles separately. Any other role is routed to `MainWindow`. |
| Student registration | `RegisterWindow.xaml.vb`, `Auth.vb` | Implemented in source; database/runtime unverified | Creates a `student` account, consistent with the public-registration rule. Validation is basic; no password-strength requirement is enforced here. |
| Password reset | `ForgotPasswordWindow.xaml.vb`, `Auth.vb` | Implemented but insecure | Updates an active account based only on email and a new password; no reset token or identity verification is required. |
| Student dashboard | `MainWindow.xaml.vb` | Partially implemented | Reads courses, announcements, activities, and reservations from MySQL. The pending-count display is populated from upcoming activities rather than pending submissions. |
| Faculty dashboard | `FacultyWindow.xaml.vb` | Partially implemented | Uses live queries, but some metrics are misleading: upcoming classes equals total courses, and bookings counts all reservations. |
| Courses and class joining | `CoursesWindow.xaml.vb` | Partially implemented | Class list and joining use SQL. No explicit student-role check or duplicate-membership handling is present in the handler. Schedule is hard-coded as “Not specified.” |
| Class creation | `CoursesWindow.xaml.vb`, `CreateCourseWindow.xaml.vb` | Implemented in source; one screen unreachable | `CoursesWindow` creation writes to MySQL in a transaction. `CreateCourseWindow` also writes to MySQL, but no launch path was found for that window. |
| Class details | `ClassDetailsWindow.xaml.vb` | Implemented in source; database/runtime unverified | Loads class, materials, and activities by course code. It does not independently check membership; access is indirectly limited by how the window is opened. |
| Student course materials and announcements | `StudentSectionWindow.xaml.vb` | Partially implemented | Reads live records for the current user’s classes. Material paths are stored; files are not uploaded or copied. |
| Activities and submissions | `StudentSectionWindow.xaml.vb` | Partially implemented | Assignment submissions use an upsert and membership check. The “file” field stores a path string, not an uploaded file. |
| Faculty content creation and grading | `StudentSectionWindow.xaml.vb` | Partially implemented | Material, announcement, and activity writes use SQL. Grading updates SQL but does not validate the grade against the activity’s maximum score or check that a row was updated. |
| Submission details/download | `SubmissionDetailWindow.xaml.vb` | Not implemented | Opening an identified submission calls `LoadSubmission`, which throws `NotImplementedException`; download and grade actions are message-only. |
| Separate faculty submissions screen | `Faculty1SubmissionsWindow.xaml.vb` | Unreachable and incomplete | No window-opening reference was found. Its collection is never populated, and “View” only displays a message. |
| Facility booking and reservations | `StudentSectionWindow.xaml.vb`, `ReservationDetailWindow.xaml.vb` | Partially implemented | The section contains live facility/reservation queries, booking insertion, and overlap checking. The check and insert are not atomic. Reservation tabs do not filter the results. |
| Alternate facility booking screen | `FacultyBooking.xaml.vb` | Demo-only and unreachable | Uses three hard-coded facilities; availability and reservation actions explicitly state they do not connect to or save to the database. |
| Reservation cancellation | `ReservationDetailWindow.xaml.vb` | Implemented in source; database/runtime unverified | Cancellation is scoped to the current user, but does not check the current status or confirm affected rows. |
| Profile and password change | `ProfileWindow.xaml.vb` | Not implemented against the database | Displays hard-coded sample faculty data. Profile save changes only local UI; password change validates fields but explicitly says database integration is not implemented. |
| Announcements management screen | `AnnouncementsWindow.xaml.vb` | Sample-only and unreachable | Uses hard-coded announcements. Search/filter operates on that sample list; create, edit, and attachment actions are message-only. |
| Admin management, reports, and settings | `AdminWindow.xaml.vb` | Sample-only | Users, courses, facilities, and bookings are in-memory sample tables. Promotions, activation, booking decisions, reports, and settings are not persisted. |
| Database test utility | `DatabaseTesting.xaml.vb` | Implemented but hazardous and unreachable | Includes live DDL and data operations. Database/table identifiers are interpolated from input; database/table deletion buttons can be destructive. No application navigation path was found. |

## C. Button and Interaction Audit

| Button/Interaction | Expected Behavior | Actual Behavior | Status |
|---|---|---|---|
| Login | Authenticate and open the correct role portal | Source routes `admin` and `instructor`; all other role names go to the student dashboard | Implemented in source; not runtime-tested |
| Register | Create a public student account | Calls account creation with the `student` role | Implemented in source; not runtime-tested |
| Forgot Password | Securely verify identity and reset credentials | Resets by email alone | Security failure |
| Course search | Filter listed classes | Filters an in-memory table | Source-connected; search expression handling was not runtime-tested |
| Semester filter | Filter by semester | Calls the same text filter; no semester-specific filtering is implemented | Partially connected |
| Course pagination | Move through class pages | Pagination controls have no click handlers | Not implemented |
| Join Class | Enroll the current student | Queries by class code and inserts membership; no explicit role or duplicate guard in the handler | Implemented in source; database/runtime unverified |
| Student assignment submit | Submit content and an assignment file | Persists text and the entered file path; does not upload the file | Partially implemented |
| Faculty material upload | Select and upload a file | File picker selects a path; SQL stores the path only | Partially implemented |
| Faculty create activity/announcement and grade | Persist class content and grades | SQL writes exist, but validation and result checks are incomplete | Partially implemented |
| Reservation tabs | Show upcoming, past, or all reservations | Handler refreshes the grid without applying a filter | Not implemented |
| Reservation cancel | Cancel an eligible reservation | Sets status to `cancelled` for the current user without checking existing status | Partially implemented |
| Admin role/status and booking actions | Persist role changes and booking decisions | Mutates only in-memory sample tables | Not connected to persistence |
| Admin reports/settings | Generate reports and save settings | Report actions show sample/message results; settings are not persisted | Not implemented |
| Profile save/change password | Persist profile and credentials | Local label update or validation message only | Not implemented |
| Submission details/download/grade | Load, download, and grade a submission | Detail load throws; download and grading only show messages | Broken/incomplete |
| Sidebar buttons on profile/reservation screens | Navigate to the labeled sections | Several are decorative and have no event handlers; logout/close is wired | Not connected |
| Database test utility buttons | Perform requested database operations | DDL and CRUD operations exist, including database/table drops | Destructive; no route found |

## D. Database Audit

- **Connection configuration:** `Auth.vb` and `DbConnector.vb` each contain a hard-coded localhost connection using the MySQL `root` account with an empty password; `Auth` also disables SSL. This is unsafe outside a tightly isolated development database.
- **Data-access boundary:** Many windows open `MySqlConnection` and issue SQL directly. This bypasses a centralized repository/data-access layer and makes consistent authorization and error handling difficult.
- **Parameterization:** Most domain SQL values are parameterized. The database test window interpolates user-entered database/table identifiers into SQL; identifiers should be validated/allowlisted rather than assembled from arbitrary input.
- **Destructive operations:** The database test window exposes `DROP DATABASE` and `DROP TABLE`. It has no confirmation or authorization gate in the inspected code.
- **Password reset:** `Auth.ResetPassword` updates an account using only its email address and the new password. This permits account takeover if an attacker knows an email address.
- **Booking consistency:** Facility conflict checking and reservation insertion are separate operations without a transaction or database-enforced overlap constraint. Concurrent requests can both pass the check.
- **Writes and CRUD coverage:** Account/course creation, submissions, reservations, material/announcement/activity creation, grading, and cancellation have SQL paths. Several UI operations—especially admin management, profile changes, announcement editing, reports, and settings—do not persist. No normal domain delete path was found; delete operations exist in the test utility.
- **Error handling:** Several handlers display raw database exception messages. `DbConnector` logs connection failures to `Console` and returns `Nothing`; its `CloseConnection` method has no callers.
- **Schema and integrity:** No schema or migration script was found, so query/table compatibility, uniqueness constraints, nullability, and foreign-key enforcement cannot be verified from this repository. Some readers use `GetString`/`GetDateTime` directly, which may fail if the database permits nulls.
- **Runtime status:** No database connection or CRUD operation was attempted. Connection availability and all query results remain unverified.

## E. Architecture Audit

The documented three-layer architecture is **not implemented as separate layers**:

- **Presentation:** WPF windows handle UI events, but also open connections, execute SQL, validate input, and perform business operations.
- **Business logic:** No distinct service or business-logic layer was found. Rules are distributed among window handlers and sometimes rely on visibility or role-based UI decisions.
- **Data access:** No repository/data-access layer was found. SQL statements and connection creation are spread across the UI classes.
- **Models and abstractions:** The project has a small `Session.UserInfo` type and several window-local data classes, but no shared domain model layer, repository interfaces, or service abstractions.
- **Authorization:** Some operations check course ownership in UI code, but role/session checks are inconsistent. `Session.CurrentUser` is globally mutable, and `AdminWindow` itself has no constructor-level role guard. UI visibility is not an adequate authorization boundary.

## F. Code Quality Audit

- **Critical security concern:** Unauthenticated, email-only password reset.
- **Credential risk:** Hard-coded database root credentials and disabled SSL.
- **Explicit crash path:** `SubmissionDetailWindow.LoadSubmission` throws `NotImplementedException`.
- **Misleading success/data:** Admin actions and profile/settings actions report success after only changing local UI or showing a message.
- **Incorrect counters/status:** `MainWindow.PendingCountText` reflects upcoming activities; faculty dashboard counts are also not semantically accurate. Student activity status is inferred from due date rather than submission state.
- **Role naming inconsistency:** Code routes `instructor` as faculty/teacher, while the project requirements describe Teacher. If persisted role values use `teacher`, those accounts will be routed to `MainWindow` instead.
- **Synchronous database calls:** SQL runs on the WPF UI thread, so slow connections or queries can freeze the interface. This is a source-based risk; no performance measurement was performed.
- **Error disclosure:** Several catch blocks expose exception details to users; the application-level unhandled-exception handler displays exception type and stack trace.
- **Connection lifecycle:** Most individual SQL paths use `Using`, but `DbConnector` retains a connection and its close method is unused.
- **Testing:** No automated tests or test project were found; input-validation, authorization, error paths, and persistence are therefore not regression-tested.

## G. UI/UX Audit

- Several actions look operational but are only placeholders or sample-data interactions, notably Admin, Profile, Announcements, Submission Details, and the alternate Faculty Booking screen.
- Search/filter controls are inconsistent: course semester filtering has no semester logic, reservation tabs do not filter, and some screens filter sample data only.
- Pagination is absent for the courses grid despite pagination-style UI; some admin pagination can advance beyond the last page.
- Static sample data and hard-coded profile information can be mistaken for current account or database information.
- Error messages frequently show raw exception text. Loading indicators are not evident in the inspected flows.
- Several windows have fixed dimensions and window-specific styling; resizing and layout behavior were not runtime-tested.
- Empty-state treatment is inconsistent. The dashboard has explicit empty-state labels, while other grids may simply appear blank.
- Some sidebar controls are decorative and do not navigate.

## H. Missing or Incomplete Features

- Secure password reset with a verified identity or one-time reset token.
- Persistent admin role promotion, activation/deactivation, course/facility management, booking approval, reporting, and settings.
- Database-backed profile updates and authenticated password changes.
- Actual file upload/storage and downloadable submission/material files.
- Implemented submission detail loading and persistent grading through the detail screen.
- Database-backed announcement create/edit/attachment handling in the standalone announcements screen.
- Working semester and reservation filters, and course pagination.
- A consolidated schema/migration strategy and safe database configuration.
- Separate business-logic and data-access layers, plus automated tests.
- A consistently enforced role model and authorization policy.

## I. Priority-Based Issue List

| Priority | Issue and affected file/method | Why it is a problem | Recommended solution |
|---|---|---|---|
| **CRITICAL** | Email-only password reset — `Auth.vb:ResetPassword`, `ForgotPasswordWindow.xaml.vb:ResetPassword_Click` | Anyone who knows an active user’s email can replace that user’s password. | Require a time-limited, single-use reset token delivered through a verified channel; avoid account-existence disclosure. |
| **CRITICAL** | Hard-coded `root`/blank-password database connection — `Auth.vb:ConnectionString`, `DbConnector.vb:GetConnection` | The deployed application carries privileged, insecure credentials and disables SSL in one connection path. | Use a least-privilege database account, protected configuration/secrets, and secure transport appropriate to deployment. |
| **HIGH** | Admin operations are sample-only — `AdminWindow.xaml.vb:InitializeTables`, `ApplyUserRole_Click`, `ToggleUserActive_Click`, `AddCourse_Click`, `AddFacility_Click`, `ApproveBooking_Click`, `DeclineBooking_Click`, `GenerateReport_Click`, `SaveSettings_Click` | The UI reports management actions that do not update the database; role promotion required by the project rules is therefore not persisted. | Connect these operations to authorized business/data services, verify affected rows, and report success only after confirmed persistence. |
| **HIGH** | Submission details fail — `SubmissionDetailWindow.xaml.vb:LoadSubmission` | Opening a submission with an ID throws `NotImplementedException`; download and grading do not persist. | Implement loading, access checks, file retrieval, and grade persistence, or remove/disable the unfinished actions. |
| **HIGH** | File “uploads” only save paths — `StudentSectionWindow.xaml.vb:ChooseMaterial_Click`, `UploadMaterial_Click`, `SubmitAssignment_Click`; `SubmissionDetailWindow.xaml.vb:Download_Click` | Other users/machines may not have access to the selected local path; the UI suggests file operations that do not transfer or retrieve files. | Store files in an authorized shared storage location and persist stable file identifiers/metadata; implement download authorization. |
| **HIGH** | Admin/sample screens give misleading results — `AnnouncementsWindow.xaml.vb`, `ProfileWindow.xaml.vb`, `FacultyBooking.xaml.vb` | Users can mistake hard-coded data and message-only actions for live functionality. | Replace sample data with authorized database-backed flows, or clearly mark/remove demo screens and actions. |
| **HIGH** | Role and authorization enforcement is inconsistent — `LoginWindow.xaml.vb:LoginButton_Click`, `CoursesWindow.xaml.vb:IsTeacher`, `StudentSectionWindow.xaml.vb:IsFaculty`, `AdminWindow.xaml.vb:New` | Role value `teacher` is not routed as `instructor`; some screens rely on UI visibility, and the admin window has no local access guard. | Standardize role values and enforce authorization in reusable business services, not only navigation or visibility. |
| **HIGH** | Database test utility has destructive actions and interpolated identifiers — `DatabaseTesting.xaml.vb:CreateDatabase`, `DeleteDatabase`, `CreateTable`, `DeleteTable`, `ReadData` | User-controlled database/table names are embedded in SQL, and drop operations can destroy data. No launch route or guard was found. | Remove from production builds or isolate behind strict developer-only controls; validate identifiers and require explicit safeguards before destructive operations. |
| **MEDIUM** | Reservation overlap check is not atomic — `StudentSectionWindow.xaml.vb:SubmitBooking_Click` | Concurrent reservations can pass the conflict query and create overlapping bookings. | Enforce conflicts transactionally with a suitable database-level strategy and test concurrent requests. |
| **MEDIUM** | Filters and counts are misleading/inert — `MainWindow.xaml.vb:LoadActivities`, `CoursesWindow.xaml.vb:SemesterComboBox_SelectionChanged`, `ReservationDetailWindow.xaml.vb:ReservationTabs_SelectionChanged` | “Pending,” semester, and reservation-tab UI does not represent the intended state/filter reliably. | Base indicators on actual persisted status and implement/verify filter predicates and grid binding. |
| **MEDIUM** | Synchronous SQL and raw exception disclosure — database handlers and `Application.xaml.vb:Application_Startup` | Slow database work can block the UI; errors may expose implementation/database details. | Use asynchronous operations with clear loading/error states, log diagnostics securely, and show user-safe messages. |
| **LOW** | Dead/unreachable windows and navigation controls — `CreateCourseWindow.xaml`, `FacultyBooking.xaml`, `Faculty1SubmissionsWindow.xaml`, `DatabaseTesting.xaml`; profile/reservation sidebars | The project contains features that users cannot reach through the application, plus controls that look navigable but have no handler. | Wire intended destinations and handlers, or remove/de-emphasize unused screens and decorative controls. |
| **LOW** | No automated tests/schema artifacts | Changes to roles, SQL behavior, and validation have no regression coverage; query compatibility cannot be verified from source alone. | Add schema/migration artifacts and automated tests for auth, role policy, data access, validation, and booking conflicts. |

## J. Overall Project Assessment

The project **builds successfully**, but the build verifies compilation only—not database connectivity or application behavior. The source shows several meaningful live SQL paths, particularly login/registration, dashboard reads, class operations, submissions, grading, and reservations. However, important areas remain demo-only or incomplete, and the admin portal currently does not persist its management operations.

The current implementation does **not** follow a clean 3-layer architecture: database access and business rules are coupled to WPF code-behind. Maintainability and reliability are further limited by the lack of automated tests and schema artifacts. The immediate risks are the insecure password-reset flow and privileged hard-coded database credentials. No feature should be considered runtime-verified until tested against a safe, configured database and the WPF application itself.

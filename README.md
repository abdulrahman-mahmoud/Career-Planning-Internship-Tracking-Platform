<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/img/logoname-white.svg">
    <img width="320" src="docs/img/logoname-black.svg" alt="CareerPath">
  </picture>
</h1>

<p align="center">
  <b>One profile, one application trail, one placement picture</b>: students build a career profile, companies publish internships, and the university finally sees how students move from courses and projects to internships.
</p>

<h4 align="center">
  <a href="#introduction">Introduction</a> |
  <a href="#user-roles">User Roles</a> |
  <a href="#database-design">Database Design</a> |
  <a href="#relational-schema">Relational Schema</a> |
  <a href="#tech-stack">Tech Stack</a> |
  <a href="#getting-started">Getting Started</a> |
  <a href="#team">Team</a>
</h4>

<h4 align="center">
  <a href="#database-design">
    <img src="https://img.shields.io/badge/CSAI%20202-Fall%202026-6366F1?style=flat-square" alt="CSAI 202, Fall 2026" />
  </a>
  <a href="#database-design">
    <img src="https://img.shields.io/badge/model-13%20entities-0EA5E9?style=flat-square" alt="13 entities" />
  </a>
  <a href="#tech-stack">
    <img src="https://img.shields.io/badge/database-SQL%20Server-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white" alt="SQL Server" />
  </a>
  <a href="#tech-stack">
    <img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10" />
  </a>
  <a href="#tech-stack">
    <img src="https://img.shields.io/badge/UI-Razor%20Pages-512BD4?style=flat-square" alt="Razor Pages" />
  </a>
  <a href="https://github.com/abdulrahman-mahmoud/Career-Planning-Internship-Tracking-Platform/commits/main">
    <img src="https://img.shields.io/github/last-commit/abdulrahman-mahmoud/Career-Planning-Internship-Tracking-Platform?label=last%20commit&color=brightgreen&style=flat-square" alt="Last commit" />
  </a>
</h4>

<img src="docs/img/banner.svg" width="100%" alt="CareerPath banner" />

## Introduction

**[CareerPath](https://github.com/abdulrahman-mahmoud/Career-Planning-Internship-Tracking-Platform)** is a web application backed by one relational database for everything a university needs between a course and a career: student profiles, internship postings, applications, and the full history of every decision.

Today that information lives in scattered spreadsheets and unstructured channels. Students lose track of where they applied, companies receive applications in inconsistent formats, and the university has no overview of how students move from courses and projects into internships. CareerPath fixes this by making every one of those steps a row in a schema that enforces the rules.

The database design is finished (Phase 2). The ASP.NET Core application in [`MyWebApp/`](MyWebApp/) is the starting point for the implementation phase.

## User Roles

Every account has exactly one role, and the role decides what the account may do.

### Student

- **Profile**: one place for education details (university, major, GPA, study year), skills with a proficiency level, courses, projects, and career goals.
- **Search**: filter internships by field, location, duration, and required skills, and see a summary of how the student's own skills match a posting.
- **Apply**: one application per internship, with an optional cover letter; withdraw while the application is still undecided.
- **Track**: follow the status of every application through its full history.
- **Stay informed**: receive notifications for status changes, deadlines, and platform announcements.

### Company Representative

- **Company profile**: maintain the profile of the one company the representative works for.
- **Postings**: create, edit, and close internships with the skills each one requires.
- **Applicants**: review and filter applicants for their postings, with access to student profiles.
- **Decisions**: move applications through their statuses, and see statistics for each posting.

### Administrator

- **Company approvals**: approve or reject company registrations before they can post anything.
- **Reference data**: maintain the shared master lists of skills and courses.
- **Accounts**: suspend or reactivate users, and create other administrator accounts.
- **Moderation**: review and remove invalid internship postings.
- **Reporting**: generate platform reports such as the most requested skills, and send platform-wide announcements.

## Database Design

The ER model has **13 entities**. Entity keys become primary keys, one-to-many relationships become foreign keys on the many side, and many-to-many relationships become associative tables.

### Entities

| # | Entity | Purpose |
|---|---|---|
| 1 | `User` | Registered account with login credentials and a role; the common account for all three user types. |
| 2 | `Student` | A student who builds a career profile and applies for internships. |
| 3 | `Administrator` | A platform administrator who approves companies and maintains reference data. |
| 4 | `CompanyRepresentative` | A person who acts for a company: posts internships and reviews applicants. |
| 5 | `Company` | An organisation offering internships; must be approved by an administrator. |
| 6 | `Internship` | A published opportunity with position, field, location, duration, and deadline. |
| 7 | `Application` | A student's application to one internship, with an optional cover letter. |
| 8 | `ApplicationStatusHistory` | Weak entity recording each status change of an application. |
| 9 | `Notification` | A message to a user about a status change, a deadline, or an announcement. |
| 10 | `Skill` | A technical or soft skill from the master list. |
| 11 | `Course` | A course from the catalogue that a student takes or has taken. |
| 12 | `Project` | A personal or academic project completed by a student. |
| 13 | `CareerGoal` | A career objective a student sets for the future. |

### ER Diagram (Mermaid)

Crow's foot notation: `||` exactly one, `|o` zero or one, `|{` one or more, `o{` zero or more. Mermaid draws the weak entity like any other, so `APPLICATION_STATUS_HISTORY` is marked here by its composite key and the identifying `has history` relationship. The associative tables (`TAKES`, `HAS_SKILL`, `DEMONSTRATES`, `REQUIRES`) exist only in the relational mapping, so they are not drawn as entities here.

```mermaid
erDiagram
    USER |o--|| STUDENT : "has"
    USER |o--|| ADMINISTRATOR : "has"
    USER |o--|| COMPANY_REPRESENTATIVE : "has"
    USER ||--o{ NOTIFICATION : "receives"

    STUDENT }o--o{ COURSE : "takes"
    STUDENT ||--o{ PROJECT : "completes"
    STUDENT ||--o{ CAREER_GOAL : "targets"
    STUDENT }o--o{ SKILL : "has skill"
    STUDENT ||--o{ APPLICATION : "submits"

    PROJECT }o--o{ SKILL : "demonstrates"
    INTERNSHIP }o--o{ SKILL : "requires"

    COMPANY ||--o{ INTERNSHIP : "publishes"
    COMPANY ||--o{ COMPANY_REPRESENTATIVE : "works for"

    INTERNSHIP ||--o{ APPLICATION : "receives"
    APPLICATION ||--|{ APPLICATION_STATUS_HISTORY : "has history"
    APPLICATION_STATUS_HISTORY |o--o{ NOTIFICATION : "sends to"

    USER {
        int UserID PK
        string Name
        string Email
        string Password
        string Role
        string AccountStatus
    }
    STUDENT {
        int StudentID PK
        int UserID FK
        string University
        string Major
        decimal GPA
        int StudyYear
    }
    ADMINISTRATOR {
        int AdminID PK
        int UserID FK
    }
    COMPANY_REPRESENTATIVE {
        int RepresentativeID PK
        int UserID FK
        int CompanyID FK
    }
    COMPANY {
        int CompanyID PK
        string CompanyName
        string Industry
        string Website
        string ApprovalStatus
    }
    INTERNSHIP {
        int InternshipID PK
        int CompanyID FK
        string PositionTitle
        string Field
        string Location
        string Duration
        date Deadline
        string Status
        string Description
    }
    APPLICATION {
        int ApplicationID PK
        int StudentID FK
        int InternshipID FK
        datetime SubmittedAt
        string CoverLetter
        string CurrentStatus
    }
    APPLICATION_STATUS_HISTORY {
        int ApplicationID PK, FK
        int HistoryID PK
        datetime DateTimeStamp
        string Status
    }
    NOTIFICATION {
        int NotificationID PK
        int UserID FK
        int ApplicationID FK "nullable, composite FK with HistoryID"
        int HistoryID FK "nullable, composite FK with ApplicationID"
        string MessageText
        datetime SendDateTime
    }
    SKILL {
        int SkillID PK
        string SkillName
        string Type
    }
    COURSE {
        int CourseID PK
        string CourseName
    }
    PROJECT {
        int ProjectID PK
        int StudentID FK
        string ProjectTitle
    }
    CAREER_GOAL {
        int GoalID PK
        int StudentID FK
        string GoalDescription
    }
```

### Application Status Lifecycle

Every application opens with a `pending` history record, and every later change appends a new row. `Application.CurrentStatus` always mirrors the newest row. Withdrawal is a status, never a delete. The implemented status set (`pending`, `Under Review`, `Accepted`, `Rejected`, `Withdrawn`) is enforced by `CHECK` constraints on both `Application.CurrentStatus` and `ApplicationStatusHistory.Status`, and mirrored by whitelists in the page models.

```mermaid
stateDiagram-v2
    [*] --> Submitted : student applies
    state "Under Review" as UnderReview
    Submitted --> UnderReview : company opens the application
    Submitted --> Withdrawn : student withdraws
    UnderReview --> Accepted : company accepts
    UnderReview --> Withdrawn : student withdraws
    Accepted --> [*]
    Withdrawn --> [*]
```

### Associative Tables

| Table | Resolves | Extra attribute |
|---|---|---|
| `TAKES` | Student–Course | Status |
| `HAS_SKILL` | Student–Skill | SkillProficiency |
| `DEMONSTRATES` | Project–Skill | – |
| `REQUIRES` | Internship–Skill | – |

Each of these uses the two referenced identifiers as a composite primary key and as foreign keys.

### Key Design Decisions

- Every account lives in `User` and has exactly one role: Student, Company Representative, or Administrator.
- A company can publish internships only after an administrator approves it (`ApprovalStatus`).
- A student can apply to a given internship only once.
- `ApplicationStatusHistory` is a weak entity with `HistoryID` as its partial key; `ApplicationID` completes the key.
- A status change can trigger notifications, so `Notification` references both the receiving `User` and the `ApplicationStatusHistory` row that caused it.
- Skills and courses are administrator-maintained master lists shared by students and internships, so no skill is duplicated per posting.
- Reports and statistics (most requested skills, applicants per internship) are produced by queries, not by extra entities.
- `AcademicDetails` (University, Major, GPA, StudyYear) is the only composite attribute, and it is flattened into `STUDENT` during mapping.
- The model has no multivalued attributes and no n-ary relationships.
- Implementation note: `APPLICATION_STATUS_HISTORY` is physically implemented with a surrogate `HistoryID` identity primary key (plus `ApplicationID` as a foreign key) instead of the composite weak-entity key above; this keeps `NOTIFICATION`'s foreign key to a single column. Its history is still one row per status change, keyed by application.
- Implementation note: status-typed columns (`Users.Role`, `Users.AccountStatus`, `Company.ApprovalStatus`, `Internship.Status`, application statuses) carry `CHECK` constraints with the exact value sets enforced by the application.
- Implementation note: `CreateTables.sql` is safe to re-run — it drops the existing tables (in FK-safe order) before recreating them, so the resulting schema is always identical.

## Relational Schema

The schema on the next image is the mapping of the ER model to tables, with primary keys and foreign keys preserved. Core relations are `USER`, `STUDENT`, `ADMINISTRATOR`, `COMPANY_REPRESENTATIVE`, `COMPANY`, `INTERNSHIP`, `APPLICATION`, `APPLICATION_STATUS_HISTORY`, `NOTIFICATION`, `SKILL`, `COURSE`, `PROJECT`, and `CAREER_GOAL`; the subtype tables reference `USER` through `UserID`.

<img src="docs/relational_schema.png" width="100%" alt="CareerPath relational schema" />

The full report also contains the entity-relationship diagrams as images:

| Diagram | File |
|---|---|
| Entities and relationships | [`docs/er_diagram.png`](docs/er_diagram.png) |
| Entities with attributes | [`docs/er_diagram_attributes.jpg`](docs/er_diagram_attributes.jpg) |
| Relational schema | [`docs/relational_schema.png`](docs/relational_schema.png) |

The written report (*Final ER Diagram and Schema Report*) is not committed to this repository because it contains team members' student IDs and contact details. Ask a team member for a copy.

## Tech Stack

| Layer | Technology |
|---|---|
| Database | Microsoft SQL Server (T-SQL) |
| Backend | ASP.NET Core 10 – Razor Pages (C#), cookie authentication with PBKDF2 password hashing |
| Frontend | The CareerPath HTML/Tailwind design integrated into Razor Pages (`MyWebApp/Pages/`), locally bundled Tailwind CSS (`wwwroot/css/tailwind.css`, generated from `tailwind.input.css` — no CDN), minimal UI JavaScript |
| Data access | Dapper + Microsoft.Data.SqlClient (ADO.NET) |

## Getting Started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and a SQL Server instance (SQL Server 2022, SQL Server Express, or LocalDB) with SSMS or Azure Data Studio for the Phase 3 scripts.

```console
git clone https://github.com/abdulrahman-mahmoud/Career-Planning-Internship-Tracking-Platform.git
cd Career-Planning-Internship-Tracking-Platform
dotnet run --project MyWebApp
```

Then open <http://localhost:5125> (you will be redirected to `/Login`). The app is a single unified ASP.NET Core application: the former `Frontend/` HTML prototypes have been integrated into the Razor pages in `MyWebApp/Pages/` and are served together with the backend — there is no separate static frontend or Cloudflare deployment anymore. The app reads and writes the `CareerPath` database through the `CareerPathDb` data layer (Dapper + Microsoft.Data.SqlClient). The schema is in [`SQL/CreateTables.sql`](SQL/CreateTables.sql), the sample data in [`SQL/InsertData.sql`](SQL/InsertData.sql), and the report queries in [`SQL/Queries/`](SQL/Queries/). To (re)create the database locally:

```console
sqlcmd -S . -E -C -i SQL/CreateTables.sql
sqlcmd -S . -E -C -d CareerPath -i SQL/InsertData.sql
```

No credentials are committed: `appsettings.json` contains a password-free placeholder. For container/SQL-auth deployments, supply the real connection string via the `ConnectionStrings__CareerPath` environment variable (e.g. `Server=127.0.0.1,1433;Database=CareerPath;User Id=sa;Password=<your-sa-password>;TrustServerCertificate=True;`). `appsettings.Development.json` overrides it with a trusted local connection under the same `CareerPath` key for local SQL Server development.

### Broadcast announcements storage

Broadcast announcements are stored in the database as `AppNotification` rows with `historyid IS NULL` (one row per recipient; the message text is `Title`, a blank line, then the body). Rows sharing the same message and send time form one announcement, which is how the admin edit/delete actions target a whole broadcast. No columns were added or removed — `historyid` is simply nullable. Application-event notifications keep a real `historyid` and are shown separately from broadcasts on the student/recruiter Notifications pages.

Admins compose/edit/delete announcements at **Admin → Announcements** (`AnnouncementService`, `MyWebApp/Services/AnnouncementService.cs`, backed by `CareerPathDb` broadcast queries). Because announcements now live in SQL Server, no persistent-disk deployment requirement applies.

### Running the SQL Server instance

The database is a SQL Server 2022 instance running in a podman container:

```console
podman run -d --name sqlserver -p 1433:1433 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<strong-sa-password>' -e MSSQL_PID=Developer mcr.microsoft.com/mssql/server:2022-latest
```

Create the `CareerPath` database and load the schema with the `sqlcmd` tool inside the container, then restore the backup if needed. The app connects using the `CareerPath` connection string from configuration — set the `ConnectionStrings__CareerPath` environment variable to the container's `sa` connection string (see above).

## Project Phases

- [x] Phase 1 – Proposal
- [x] Phase 2 – Final ER diagram and relational schema
- [x] Phase 3 – Implementation and queries
  - [x] `sql/` schema script, constraints, and sample data
  - [x] Role-based pages wired to SQL Server
  - [x] Report queries (most requested skills, applicants per internship)

## Team

| Name |
|---|
| Abdel-Rahman Mahmoud |
| Hassan Nezar |
| Omar Saeed |
| Amr Ashraf Hamdi |

### Workload Distribution

Workload is distributed **vertically**: each member owns a feature slice end-to-end (database, backend logic, and UI) and contributes to every phase.

| Member | Analysis | Design (ER/Schema) | Implementation Phase 1 (GUI + data + queries) | Implementation Phase 2 (logic + integration) |
|---|---|---|---|---|
| **Abdel-Rahman Mahmoud** (team leader) | Idea #1 write-up; overall proposal structure | `User`, `Administrator`, `CompanyRepresentative` | Auth screens (login/signup/change password); accounts seed data; `01_accounts.sql` | Authentication & security (PBKDF2 hashing, cookie auth, role authorization), admin accounts + create-admin, company-approval account activation |
| **Hassan Nezar** | Student user functionalities (profile, skills, courses) | `Student`, `Skill`, `Course`, `Project`, `CareerGoal` + `TAKES`, `HAS_SKILL`, `DEMONSTRATES` | Student profile screens; skills/courses/projects seed rows; `02_student_profile.sql` | Profile CRUD incl. custom-skill creation, delete buttons (skills/courses/projects/goals), project demonstrated-skills, profile validation |
| **Omar Saeed** | Company-rep functionalities (postings, applicants) | `Application`, `ApplicationStatusHistory`, `Notification` | Internships directory + my-applications screens; applications/history seed rows; `04/05/08` queries | Directory search/filter, skill-match computation, apply-once + withdraw with state checks, status-history & notification generation |
| **Amr Ashraf Hamdi** | Admin functionalities (approvals, reports, master data) | `Company`, `Internship` + `REQUIRES`; schema FK/CHECK review | Recruiter + admin screens (postings, approvals, reports); companies/internships seed; `03/06/07/09` queries | Company profile & approval gate, posting CRUD + close, applicant review/status changes, posting statistics, admin overview/reports, announcements, skills/courses master-data admin |

Shared by all four members: ER diagram sessions (initial and final versions), schema mapping review, seed-data generation for the assigned entities, and testing each other's slices.

CSAI 202 – Introduction to Database Systems · Fall 2026.

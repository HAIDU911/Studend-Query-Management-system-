# SQMS — Student Query Management System

A university query desk: students submit academic, finance and campus requests, departments answer
them, and the registrar sees the whole picture. Built with **ASP.NET Core 8 MVC + Web API**, **EF Core
8** and **SQL Server**, with a hand-built Tailwind UI and a Postman collection of 29 tested requests.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core%20MVC-8.0-512BD4)
![EF Core](https://img.shields.io/badge/EF%20Core-8.0-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927)
![Postman](https://img.shields.io/badge/Postman-29%20requests%20%C2%B7%2092%20assertions-FF6C37)
![License](https://img.shields.io/badge/License-MIT-2ea44f)

---

## Table of contents

- [Why this project](#why-this-project)
- [Modules at a glance](#modules-at-a-glance)
- [Screenshots](#screenshots)
  - [Sign in and registration](#sign-in-and-registration)
  - [Student module](#student-module)
  - [Staff module](#staff-module)
  - [Admin module](#admin-module)
  - [Error and validation states](#error-and-validation-states)
- [Tech stack](#tech-stack)
- [Run it](#run-it)
- [Demo accounts](#demo-accounts)
- [Project structure](#project-structure)
- [Business rules](#business-rules)
- [REST API](#rest-api)
- [Testing with Postman](#testing-with-postman)
- [Database](#database)
- [Roadmap](#roadmap)
- [License](#license)

---

## Why this project

University offices answer the same questions by email, phone and walk-ins, so nothing is tracked and
nothing is accountable. SQMS puts one queue in front of them:

- **One route per topic.** A category (fees, results, hostel, portal, documents) sends the query to
  the department that owns it.
- **A visible lifecycle.** Submitted → Assigned → In Progress → Resolved → Closed, with a permanent
  reference such as `Q-2026-0142`.
- **Two conversations in one thread.** Students and staff see the public conversation; staff notes
  stay internal.
- **Role-based access with ownership checks.** Enforced on the page and on the API, not only in the UI.
- **An audit-friendly dashboard.** Volume per department and per status, plus recent activity.

## Modules at a glance

| Module | Who uses it | What it does |
| --- | --- | --- |
| **Authentication** | Everyone | Cookie sign-in and sign-out, student self-registration, deactivated-account lockout, antiforgery on every form |
| **Student** | Students | My Queries list with search, status and priority filters; submit, edit and delete while `Submitted`; reply; reopen once; close when resolved |
| **Staff** | Department staff | Department home with workload figures and median first response; department queue; detail page with status updates, public replies and internal notes |
| **Admin** | Registrar / administrator | University-wide dashboard, all queries with routing and close, user management with slide-over drawer and activate/deactivate, departments and categories |

## Screenshots

All screenshots are real captures of the running application (ASP.NET Core serving
`wwwroot/css/site.css`, seeded demo data).

### Sign in and registration

| Sign in | Registration |
| --- | --- |
| <img src="Docs/Screenshots/01-login.png" width="420" alt="Sign-in page with email and password fields" /> | <img src="Docs/Screenshots/03-register.png" width="420" alt="Student registration page" /> |
| <sub>Single sign-in for all three roles; the role decides the landing page.</sub> | <sub>Students self-register with a university email and registration number.</sub> |

### Student module

| My Queries | Submit a new query |
| --- | --- |
| <img src="Docs/Screenshots/10-student-myqueries.png" width="420" alt="Student list of queries with filters" /> | <img src="Docs/Screenshots/11-student-new.png" width="420" alt="New query form with category and priority" /> |
| <sub>Counters, search, status and priority filters, paging.</sub> | <sub>Category picks the department; priority drives the queue order.</sub> |

| Query detail | Edit query |
| --- | --- |
| <img src="Docs/Screenshots/12-student-detail.png" width="420" alt="Student query detail with conversation" /> | <img src="Docs/Screenshots/13-student-edit.png" width="420" alt="Edit query form" /> |
| <sub>Conversation, status timeline and the owner-only actions.</sub> | <sub>Editing is allowed only while the query is `Submitted`.</sub> |

### Staff module

| Department home | Department queue |
| --- | --- |
| <img src="Docs/Screenshots/20-staff-home.png" width="420" alt="Staff home with workload figures" /> | <img src="Docs/Screenshots/21-staff-queue.png" width="420" alt="Department queue table" /> |
| <sub>Open, high-priority and assigned counts, median first response.</sub> | <sub>Only queries routed to the staff member's own department.</sub> |

| Query detail with internal note | After a status update |
| --- | --- |
| <img src="Docs/Screenshots/22-staff-detail.png" width="420" alt="Staff detail page showing an internal note" /> | <img src="Docs/Screenshots/41-staff-after.png" width="420" alt="Staff detail page after resolving a query" /> |
| <sub>Public reply and internal note in one thread; notes are hidden from students.</sub> | <sub>Status change plus confirmation toast, audited in the timeline.</sub> |

### Admin module

| System overview | All queries |
| --- | --- |
| <img src="Docs/Screenshots/30-admin-dashboard.png" width="420" alt="Admin dashboard with counts per department and status" /> | <img src="Docs/Screenshots/31-admin-queries.png" width="420" alt="Admin list of all queries" /> |
| <sub>Volume per department and per status, plus recent activity.</sub> | <sub>Every query, with routing and close actions.</sub> |

| Users management | Add / edit user drawer |
| --- | --- |
| <img src="Docs/Screenshots/32-admin-users.png" width="420" alt="Admin users table" /> | <img src="Docs/Screenshots/33-admin-users-drawer.png" width="420" alt="Slide-over drawer to add a user" /> |
| <sub>Create, edit, deactivate and reactivate accounts.</sub> | <sub>Role-aware form: department for staff, registration number for students.</sub> |

| Departments and categories | Drawer validation |
| --- | --- |
| <img src="Docs/Screenshots/34-admin-departments.png" width="420" alt="Admin departments and categories" /> | <img src="Docs/Screenshots/42-drawer-errors.png" width="420" alt="Drawer showing field errors" /> |
| <sub>Routing table for the whole university, with usage counts.</sub> | <sub>Server-side field errors come back inside the drawer.</sub> |

### Error and validation states

| Wrong password | Deactivated account |
| --- | --- |
| <img src="Docs/Screenshots/02-login-error.png" width="420" alt="Sign-in page with wrong password error" /> | <img src="Docs/Screenshots/43-deactivated.png" width="420" alt="Sign-in page with account deactivated message" /> |
| <sub>One message for a wrong email or a wrong password.</sub> | <sub>A deactivated account keeps its history but loses access.</sub> |

| Form validation | Registration validation |
| --- | --- |
| <img src="Docs/Screenshots/40-validation.png" width="420" alt="New query form with validation messages" /> | <img src="Docs/Screenshots/44-register-errors.png" width="420" alt="Registration form with validation messages" /> |
| <sub>Summary banner plus per-field messages.</sub> | <sub>Format rules for email, registration number and password.</sub> |

| 404 | 403 (ownership) |
| --- | --- |
| <img src="Docs/Screenshots/04-404.png" width="420" alt="404 page" /> | <img src="Docs/Screenshots/14-student-forbidden.png" width="420" alt="403 access denied page" /> |
| <sub>Friendly page for a missing route or a deleted query.</sub> | <sub>A student opening a staff page gets 403, not a silent redirect.</sub> |

## Tech stack

| Layer | Choice |
| --- | --- |
| Framework | ASP.NET Core 8 MVC (`[Authorize(Roles = ...)]` on every controller) |
| API | ASP.NET Core Web API controllers in `SQMS/Api/`, DTOs only |
| Data | EF Core 8, SQL Server / LocalDB (SQLite option for Linux, macOS and CI) |
| Auth | Cookie authentication, `PasswordHasher<User>` (salted PBKDF2), antiforgery on all POSTs |
| UI | Razor views, Tailwind CSS 3 compiled to `wwwroot/css/site.css`, self-hosted IBM Plex + Material Symbols |
| Tests | Postman collection with 29 requests and 92 assertions |

## Run it

**Requirements:** .NET 8 SDK (or newer) and SQL Server or SQL Server LocalDB.

```bash
git clone https://github.com/HAIDU911/Studend-Query-Management-system-.git
cd Studend-Query-Management-system-/SQMS
dotnet run
```

The first start creates the database, seeds five departments, six categories, seven users and six
sample queries. If only a newer runtime is installed, add `DOTNET_ROLL_FORWARD=LatestMajor`.

### Run with SQLite (Linux, macOS, CI)

No SQL Server? Point the connection string at a file and the app uses SQLite instead — the same
models, seeding and rules:

```bash
cd SQMS
ConnectionStrings__DefaultConnection="Data Source=Data/sqms.db" \
  ASPNETCORE_URLS="http://localhost:5141" dotnet run
```

> The SQLite database is created on first start and is git-ignored.

### Run from VS Code

Open the folder that contains `.vscode/`, then press **F5**. The `SQMS (http)` profile listens on
`http://localhost:5141`; the `SQMS (https)` profile adds a self-signed certificate.

## Demo accounts

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@university.edu.pk` | `Admin@12345` |
| Staff — Finance & Fees | `kamran.siddiqui@university.edu.pk` | `Sqms@12345` |
| Staff — Examinations | `sana.rauf@university.edu.pk` | `Sqms@12345` |
| Staff — Hostel Office | `imran.qureshi@university.edu.pk` | `Sqms@12345` |
| Student | `ayesha.tariq@university.edu.pk` | `Sqms@12345` |
| Student | `bilal.khan@university.edu.pk` | `Sqms@12345` |

Seed passwords live in `SQMS/appsettings.json` (`Seed` section) and are sample values only. Passwords
are stored as salted hashes, never as plain text.

## Project structure

```
SQMS/
  Models/         User, Department, QueryCategory, StudentQuery, QueryResponse, enums
  Data/           ApplicationDbContext, DbSeeder
  Services/       QueryRules (all business and ownership rules), AuthService, helpers
  ViewModels/     form and list models — views never bind to entities
  Controllers/    Account, Home, Student, Staff, Admin
  Api/            AuthApiController, QueriesApiController, Dtos/
  Views/          Razor views, _Layout (role-based menu), _PublicLayout
  Database/       SqmsDB.sql — hand-written schema script
  Styles/         Tailwind input; wwwroot/css/site.css is the built stylesheet
Postman/          collection and environment (29 requests, 92 assertions)
Docs/             screenshots, Assignment 4 report, newman run log
```

## Business rules

| Rule | Where it lives |
| --- | --- |
| A student sees only their own queries; staff only their department; admin all | `QueryRules.CanView`, `QueryRules.VisibleTo` |
| Internal notes never reach a student (page or API) | `QueryDetailsBuilder`, `QueriesApiController` |
| Students edit or delete only while `Submitted` | `QueryRules.StudentCanEditOrDelete` |
| A resolved query can be reopened once | `QueryRules.StudentCanReopen` |
| Staff may set Assigned / In Progress / Resolved; only the student or an admin closes | `QueryRules.TryChangeStatus` |
| A deactivated user loses access immediately | cookie `OnValidatePrincipal` in `Program.cs` |
| API calls get `401`/`403`, never an HTML redirect | cookie redirect events for `/api` |
| Only local return URLs are followed after sign-in | `AccountController.Login` |

## REST API

| Endpoint | Verb | Who | Success | Failures |
| --- | --- | --- | --- | --- |
| `/api/auth/login` | POST | Anyone | 200 | 400, 401 |
| `/api/auth/logout` | POST | Signed in | 204 | 401 |
| `/api/queries` | GET | Staff, Admin | 200 | 400, 401, 403 |
| `/api/queries/{id}` | GET | Owner, staff (own dept), admin | 200 | 401, 403, 404 |
| `/api/queries` | POST | Student | 201 | 400, 401, 403 |
| `/api/queries/{id}/status` | PUT | Staff, Admin | 204 | 400, 401, 403, 404 |
| `/api/queries/{id}/responses` | POST | Owner, Staff | 201 | 400, 401, 403, 404 |
| `/api/queries/{id}` | DELETE | Admin | 204 | 401, 403, 404 |
| `/api/queries/stats` | GET | Staff, Admin | 200 | 401, 403 |

The API shares the cookie session with the website, so Postman signs in once and keeps the cookie.

## Testing with Postman

Import `Postman/SQMS_API.postman_collection.json` and
`Postman/SQMS_Local.postman_environment.json`, select the **SQMS Local** environment and run the
collection. The run signs in, creates a query, reuses its id, and covers every success and failure
code: **29 requests, 92 assertions, 0 failures**.

Evidence: [`Docs/Assignment-4-Report.md`](Docs/Assignment-4-Report.md) and
[`Docs/postman-newman-run.json`](Docs/postman-newman-run.json).

## Database

Five tables with restricted deletes so query history is never lost silently: `Users`,
`Departments`, `QueryCategories`, `Queries`, `QueryResponses`. EF Core `EnsureCreated()` builds the
schema on first start; `SQMS/Database/SqmsDB.sql` is the equivalent SQL script.

## Roadmap

- OpenAPI/Swagger UI for the Web API.
- Email notification when a query changes status.
- Attachment upload for fee challans and transcripts.
- CSV export for the registrar reports.

## License

[MIT](LICENSE) © 2026 HAIDU911

# Student Query Management System (SQMS)

ASP.NET Core 8 MVC web application (Assignment No. 3) with a RESTful Web API and a Postman test
collection (Assignment No. 4). The UI is implemented from the "Calm Administrative Clarity" Figma/Stitch design.

## Run it

Requirements: .NET 8 SDK, SQL Server or SQL Server LocalDB (installed with Visual Studio).

```bash
cd SQMS
dotnet run            # or press F5 in Visual Studio
```

In VS Code, open the `sqms-checkout` folder and press **F5**, then choose **SQMS (http) — no
certificate needed** from the dropdown (the profiles live in `.vscode/launch.json`, and they set
`DOTNET_ROLL_FORWARD` so the app also starts when only a newer .NET runtime is installed).

The first start creates the `SqmsDB` database and seeds the administrator, demo users, departments,
categories and sample queries. The connection string and the seed passwords live in
`SQMS/appsettings.json` (sample values only; change them for any real deployment).

| Role    | Email                                | Password      |
|---------|--------------------------------------|---------------|
| Admin   | admin@university.edu.pk              | Admin@12345   |
| Staff (Finance & Fees) | kamran.siddiqui@university.edu.pk | Sqms@12345 |
| Staff (Examinations)   | sana.rauf@university.edu.pk       | Sqms@12345 |
| Staff (Hostel Office)  | imran.qureshi@university.edu.pk   | Sqms@12345 |
| Student | ayesha.tariq@university.edu.pk       | Sqms@12345    |
| Student | bilal.khan@university.edu.pk         | Sqms@12345    |

Passwords are stored as salted PBKDF2 hashes (ASP.NET Core `PasswordHasher`), never as plain text.

### EF Core migrations (optional)
The app calls `EnsureCreated()` so it runs with no extra steps. To use migrations instead:
```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project SQMS
```
then replace `EnsureCreatedAsync()` with `Migrate()` in `Data/DbSeeder.cs`.
`SQMS/Database/SqmsDB.sql` is the equivalent hand-written schema script.

## Project structure

```
SQMS/
  Models/        entities + enums (User, Department, QueryCategory, StudentQuery, QueryResponse)
  Data/          ApplicationDbContext, DbSeeder
  Services/      QueryRules (all business/ownership rules), AuthService, helpers
  ViewModels/    form and list models (views never bind to entities)
  Controllers/   Account, Home, Student, Staff, Admin   (MVC)
  Api/           AuthApiController, QueriesApiController, Dtos/   (Web API)
  Views/         one folder per controller, shared _Layout (role-based menu), _PublicLayout
  Styles/        Tailwind input;  wwwroot/css/site.css is the built stylesheet
Postman/         collection + environment (29 requests, 92 assertions)
Docs/Screenshots pages of every role, for the report
```

## Security and rules (where to point in the viva)
* `[Authorize(Roles = ...)]` on every MVC controller and API action; `[ValidateAntiForgeryToken]` on every MVC POST.
* **Ownership:** `QueryRules.CanView` — a student only reaches their own queries (403 otherwise); staff only their department; admin all.
* **Internal notes** are filtered out in `QueryDetailsBuilder` and the API for students.
* Student may edit/delete only while `Submitted`; reopen a `Resolved` query once; follow-up while not `Closed`.
* Only the student or an administrator closes a query; staff may set Assigned / In Progress / Resolved.
* Deactivating a user takes effect immediately (cookie validated against `IsActive` on every request).
* Cookie events return `401/403` (not a redirect) for paths starting with `/api`.

## Web API (Assignment 4)

| Endpoint | Verb | Who | Success | Failures |
|---|---|---|---|---|
| `/api/auth/login` | POST | Anyone | 200 | 401 |
| `/api/queries` | GET | Staff, Admin | 200 | 401, 403 |
| `/api/queries/{id}` | GET | Owner, Staff (own dept), Admin | 200 | 401, 403, 404 |
| `/api/queries` | POST | Student | 201 | 400, 401, 403 |
| `/api/queries/{id}/status` | PUT | Staff, Admin | 204 | 400, 403, 404 |
| `/api/queries/{id}/responses` | POST | Owner, Staff | 201 | 400, 403, 404 |
| `/api/queries/{id}` | DELETE | Admin | 204 | 403, 404 |
| `/api/queries/stats` (bonus) | GET | Staff, Admin | 200 | 401, 403 |
| `/api/auth/logout` | POST | Signed in | 204 | 401 |

Import both files from `Postman/` and pick the **SQMS Local** environment: `baseUrl` is preset to
`http://localhost:5141`, the address of the VS Code `SQMS (http)` profile. If you run the https
profile instead, change `baseUrl` to `https://localhost:7141` and turn off *SSL certificate
verification* in Postman settings for the dev certificate. Run the collection with the Collection
Runner — the first request signs in and Postman keeps the cookie.

### Test evidence (Assignment 4 report)
`Docs/Assignment-4-Report.md` lists the endpoints, the completed results table and the problems
solved. The table was produced by running the exported collection against the running app:
**29 requests, 92 assertions, 0 failures, average 64 ms** — machine-readable copy in
`Docs/postman-newman-run.json`. The per-request and Collection Runner screenshots still have to be
taken in the Postman desktop app; section 6 of the report has the exact steps.

## Building
`dotnet build` works with the .NET 8 SDK or newer: the repo-local `global.json` pins 8.0.100 with
`rollForward: latestMajor`. If only a newer runtime is installed, run the app with
`DOTNET_ROLL_FORWARD=LatestMajor dotnet run`.

## Rebuilding the stylesheet (only if you edit views)
```bash
cd SQMS
npm install
npm run build:css
```
Fonts and icons are self-hosted in `wwwroot/fonts`, so the site works offline.

# Assignment No. 4 — Student Query Management System (Web API and Postman Testing)

Course: Visual Programming · Technology: ASP.NET Core 8 MVC + Web API, EF Core 8, SQL Server (LocalDB)
Project: `SQMS/` (the Assignment No. 3 application, extended with a RESTful API)

This report covers the deliverables in section 8 of the assignment: the implemented endpoints,
the Postman evidence, the completed results table and the problems faced. The table below was
produced by **actually executing** the exported collection against a running instance of the
application, so every "Actual" code is measured, not predicted.

## 1. API endpoints implemented

All controllers live in `SQMS/Api/`, are marked `[ApiController]` with an `api/…` route, use the
same `ApplicationDbContext` through dependency injection, and return DTOs from
`SQMS/Api/Dtos/ApiDtos.cs` — never entities, never password hashes, and internal notes are
filtered out for student callers.

| Endpoint | Verb | Who can use it | Success | Failure cases | Controller / action |
| --- | --- | --- | --- | --- | --- |
| `/api/auth/login` | POST | Anyone | 200 | 400 (validation), 401 | `AuthApiController.Login` |
| `/api/auth/logout` | POST | Signed in | 204 | 401 | `AuthApiController.Logout` |
| `/api/queries` | GET | Staff, Admin | 200 | 400 (bad status filter), 401, 403 | `QueriesApiController.GetAll` |
| `/api/queries/{id}` | GET | Owner, Staff (own department), Admin | 200 | 401, 403, 404 | `QueriesApiController.GetById` |
| `/api/queries` | POST | Student | 201 | 400, 401, 403 | `QueriesApiController.Create` |
| `/api/queries/{id}/status` | PUT | Staff, Admin | 204 | 400, 401, 403, 404 | `QueriesApiController.UpdateStatus` |
| `/api/queries/{id}/responses` | POST | Owner, Staff | 201 | 400, 401, 403, 404 | `QueriesApiController.AddResponse` |
| `/api/queries/{id}` | DELETE | Admin | 204 | 401, 403, 404 | `QueriesApiController.Delete` |
| `/api/queries/stats` | GET | Staff, Admin | 200 | 401, 403 | `QueriesApiController.GetStats` (bonus: queries per status) |

How the section 5 requirements are met:

* **Correct helper methods** — `Ok`, `CreatedAtAction` (POST query and POST response), `NoContent`,
  `BadRequest`, `NotFound`, `Unauthorized`, `Forbid`.
* **Cookie authentication** — `/api/auth/login` calls `SignInAsync` on the same
  `CookieAuthenticationDefaults.AuthenticationScheme` the MVC pages use, so Postman keeps the
  `.SQMS.Auth` cookie and every later request is authenticated.
* **401/403 instead of redirects** — `Program.cs` overrides `OnRedirectToLogin` and
  `OnRedirectToAccessDenied`: any path starting with `/api` gets the bare status code, other paths
  keep the normal redirect to the login or access-denied page.
* **Model validation** — `ModelState.IsValid` is checked in every POST/PUT action; `[ApiController]`
  also produces automatic 400 ProblemDetails for malformed JSON.
* **Status whitelist** — `UiHelpers.TryParseStatus` accepts only Submitted, Assigned, In Progress,
  Resolved and Closed (spaces optional); numbers and unknown words are rejected with 400.
* **Ownership** — `QueryRules.CanView` returns false for another student's query (403), staff are
  limited to their own department, and `QueryRules.TryChangeStatus` stops staff from closing a
  query. A student sending `isInternalNote: true` gets 400.

## 2. Postman artifacts

| File | Contents |
| --- | --- |
| `Postman/SQMS_API.postman_collection.json` | Collection **SQMS API**: 29 requests, 3–4 `pm.test` scripts each (status code, response time under 2000 ms, and a body check) — 92 assertions in total |
| `Postman/SQMS_Local.postman_environment.json` | Environment **SQMS Local**: `baseUrl` plus the three demo accounts, `categoryId`, `missingId`, `otherStudentQueryId`, `otherDeptQueryId` and the `queryId` that request 05 saves with `pm.environment.set` for the later requests |

To reproduce in the Postman desktop app: start the app (in VS Code press **F5** and choose the
**SQMS (http)** profile — see *Run it from VS Code* in `README.md`), import both files, choose **SQMS Local**
in the environment dropdown, then select the collection and press **Run** (Collection Runner).
`baseUrl` is preset to `http://localhost:5141`, the address of the VS Code **SQMS (http)** profile,
so no certificate prompt is involved. If you run the https profile instead, set `baseUrl` to
`https://localhost:7141` and turn off **SSL certificate verification** (Settings → General), because
the ASP.NET development certificate is self-signed. The first request signs in as a student;
requests 16 and 25 switch to the staff and admin accounts.

## 3. Results table

Executed end-to-end against the running app at `http://localhost:5141`; the Postman desktop app's
Collection Runner runs these same two files, in this same order. Requests run in order, so the
`{{queryId}}` created by request 05 is reused by 07, 10–14, 18–24 and deleted by 28. Every run
creates a fresh query, so the collection can be run again without resetting the database.

| # | Request | Verb | URL | Expected | Actual | Pass/Fail |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 01 Login as student (success) | POST | `/api/auth/login` | 200 | 200 | Pass |
| 2 | 02 Login with wrong password (failure) | POST | `/api/auth/login` | 401 | 401 | Pass |
| 3 | 03 Login as student again | POST | `/api/auth/login` | 200 | 200 | Pass |
| 4 | 04 GET all queries as student (forbidden) | GET | `/api/queries` | 403 | 403 | Pass |
| 5 | 05 POST new query (success) | POST | `/api/queries` | 201 | 201 | Pass |
| 6 | 06 POST new query with invalid data (failure) | POST | `/api/queries` | 400 | 400 | Pass |
| 7 | 07 GET own query by id (success) | GET | `/api/queries/{{queryId}}` | 200 | 200 | Pass |
| 8 | 08 GET query that does not exist (failure) | GET | `/api/queries/{{missingId}}` | 404 | 404 | Pass |
| 9 | 09 GET another student's query (forbidden) | GET | `/api/queries/{{otherStudentQueryId}}` | 403 | 403 | Pass |
| 10 | 10 POST response as owner (success) | POST | `/api/queries/{{queryId}}/responses` | 201 | 201 | Pass |
| 11 | 11 POST empty response (failure) | POST | `/api/queries/{{queryId}}/responses` | 400 | 400 | Pass |
| 12 | 12 POST response to missing query (failure) | POST | `/api/queries/{{missingId}}/responses` | 404 | 404 | Pass |
| 13 | 13 PUT status as student (forbidden) | PUT | `/api/queries/{{queryId}}/status` | 403 | 403 | Pass |
| 14 | 14 DELETE as student (forbidden) | DELETE | `/api/queries/{{queryId}}` | 403 | 403 | Pass |
| 15 | 15 GET all queries without logging in (unauthorized) | GET | `/api/queries` | 401 | 401 | Pass |
| 16 | 16 Login as staff (success) | POST | `/api/auth/login` | 200 | 200 | Pass |
| 17 | 17 GET all queries as staff (success) | GET | `/api/queries` | 200 | 200 | Pass |
| 18 | 18 PUT status to In Progress (success) | PUT | `/api/queries/{{queryId}}/status` | 204 | 204 | Pass |
| 19 | 19 PUT invalid status (failure) | PUT | `/api/queries/{{queryId}}/status` | 400 | 400 | Pass |
| 20 | 20 PUT status on missing query (failure) | PUT | `/api/queries/{{missingId}}/status` | 404 | 404 | Pass |
| 21 | 21 PUT status on another department's query (forbidden) | PUT | `/api/queries/{{otherDeptQueryId}}/status` | 403 | 403 | Pass |
| 22 | 22 POST internal note as staff (success) | POST | `/api/queries/{{queryId}}/responses` | 201 | 201 | Pass |
| 23 | 23 GET query as staff shows internal note (success) | GET | `/api/queries/{{queryId}}` | 200 | 200 | Pass |
| 24 | 24 DELETE as staff (forbidden) | DELETE | `/api/queries/{{queryId}}` | 403 | 403 | Pass |
| 25 | 25 Login as admin (success) | POST | `/api/auth/login` | 200 | 200 | Pass |
| 26 | 26 GET queries per status (bonus endpoint) | GET | `/api/queries/stats` | 200 | 200 | Pass |
| 27 | 27 DELETE missing query (failure) | DELETE | `/api/queries/{{missingId}}` | 404 | 404 | Pass |
| 28 | 28 DELETE query (success) | DELETE | `/api/queries/{{queryId}}` | 204 | 204 | Pass |
| 29 | 29 GET deleted query (failure) | GET | `/api/queries/{{queryId}}` | 404 | 404 | Pass |

Run summary: **29 requests, 0 failed · 92 assertions, 0 failed · average response time 64 ms
(min 3 ms, max 240 ms) · total run 4.3 s**. Machine-readable copy of the run:
`Docs/postman-newman-run.json`.

Every endpoint has at least one success and one failure case, as required by section 6.
Covered failure codes: **400, 401, 403, 404** (400 and 401 from the login and validation
requests, 403 from all four ownership/role checks, 404 from all missing-id requests).

## 4. Bonus items

| Bonus | Status |
| --- | --- |
| Extra endpoint with the number of queries per status | Done — `GET /api/queries/stats`, tested by request 26 |
| Postman script that saves the new id and reuses it | Done — request 05 runs `pm.environment.set("queryId", …)`, used by 10 requests and deleted by 28 |
| Swagger / OpenAPI documentation | Not done (depends on Swashbuckle; the DTO XML comments in `ApiDtos.cs` are ready for it) |
| JWT instead of cookies | Not done — the assignment requires the cookie scheme shared with the MVC site |

## 5. Problems faced and how they were solved

1. **API calls were redirected to the HTML login page instead of returning 401.** The default cookie
   handler answers `302 → /Account/Login?ReturnUrl=…`, which Postman reports as an error unrelated to
   the endpoint. Fixed by customising `CookieAuthenticationOptions.Events.OnRedirectToLogin` and
   `OnRedirectToAccessDenied` in `Program.cs`: paths under `/api` now get 401/403 with an empty body,
   and the MVC pages keep their friendly redirect.
2. **`UseStatusCodePagesWithReExecute("/Home/HttpStatus")` rewrote 401/403/404 into an HTML page.**
   Wrapped that middleware in `app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), …)`
   so only the website gets the styled error pages while the API keeps its bare status code.
3. **Antiforgery blocked the JSON POSTs.** MVC form posts need `[ValidateAntiForgeryToken]`, but API
   clients cannot supply a token, so they received 400. The API controllers carry
   `[IgnoreAntiforgeryToken]`; the MVC controllers keep the attribute, so the browser forms stay protected.
4. **A student could read another student's query by changing the id in the URL.** Ownership was
   duplicated in several places and drifted. All of it was moved into `QueryRules.CanView` /
   `QueryRules.VisibleTo`, which both the MVC controllers and the API call, so there is one rule.
   Verified by requests 09, 13, 14 and 21.
5. **Internal notes leaked to students.** `GetById` selected every response. The query now filters
   `!IsInternalNote` for student callers, which also matches `QueryDetailsBuilder` used by the MVC
   details page — request 23 proves staff still see the note.
6. **Enum values were accepted as statuses** (`status: 3` set "Resolved"). `UiHelpers.TryParseStatus`
   now matches only the five status names, ignoring case and spaces, and the endpoint answers 400
   otherwise — request 19.
7. **The project did not compile with a newer SDK.** `foreach (var p in Enum.GetValues<QueryPriority>().Reverse())`
   in `Views/Student/Index.cshtml` and `Views/Staff/Queue.cshtml` binds to `MemoryExtensions.Reverse<T>(Span<T>)`
   (which returns `void`) once C# 13+ prefer the implicit array-to-`Span` conversion, giving
   *CS1579: foreach cannot operate on variables of type 'void'*. Replaced with
   `.OrderByDescending(p => p)`, which produces the same High → Medium → Low order on every SDK.
   The project now builds with SDK 8 and newer (a repo-local `global.json` uses `rollForward: latestMajor`).

## 6. Capturing the Postman screenshots

The code, the collection and the results table are in place. The screenshots have to come from the
Postman desktop app, because only the app renders the **Test Results** tab and the Runner summary.
The filename for every shot is listed in `Docs/Postman-Screenshots/README.md`, which doubles as the
checklist for the steps below.

1. Start the app: in VS Code open `sqms-checkout`, press **F5** and choose
   **SQMS (http) — no certificate needed** (it listens on `http://localhost:5141`).
2. In Postman: `Import` both files from `Postman/`, then pick **SQMS Local** in the environment
   dropdown at the top right. `baseUrl` already points at `http://localhost:5141`.
3. For each request in the order of section 3: open it, press **Send**, then screenshot the window
   with the **Test Results** tab open — it should read *All tests passed* with 3–4 rows. Save as
   `Docs/Postman-Screenshots/NN-<request-name>.png`, numbered like the results table.
4. Select the collection → **Run** → **Run SQMS API**. When it finishes, screenshot the summary
   (**29 requests, 0 failed · 92 assertions, 0 failed**) as
   `Docs/Postman-Screenshots/00-runner-summary.png`.
5. Paste the images into the **§7 Screenshots** section at the end of this report, in that order.
6. Export this document to PDF or Word and pack it with the solution (`SQMS/` without `bin`/`obj`),
   `Postman/*.json` and `Docs/`.

Requests 1 and 3 sign in as the student, 16 as staff and 25 as admin, so keep the order — the
Runner does, and the saved `.SQMS.Auth` cookie carries from request to request.

## 7. Screenshots

The images below are captured with the steps in section 6 and named as listed in
`Docs/Postman-Screenshots/README.md`. Each one shows the request, its status code and the
**Test Results** tab with every assertion green, so it can be checked row by row against section 3.

**Collection Runner summary** — 29 requests, 0 failed · 92 assertions, 0 failed:

> `00-runner-summary.png`

**Per-request screenshots**, in results-table order (`01-…` to `29-…`):

> Paste the images here in numeric order, one caption per row: *request number, name, expected and
> actual status* — for example *07 GET own query by id (success) — 200 / 200*.

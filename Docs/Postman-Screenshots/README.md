# Postman screenshots

Evidence for section 3 (results table) and section 6 (screenshots) of
`Docs/Assignment-4-Report.md`. Take every image in the Postman **desktop app**, because only it
renders the **Test Results** tab and the Runner summary.

This folder is separate from `Docs/Screenshots/`, which holds the Assignment 3 website screenshots.
Do not mix the two sets.

## Naming scheme

`NN-<request-name>.png` — the two-digit request number from the results table, then the request
name in lowercase with hyphens instead of spaces, apostrophes and brackets dropped.
`00-runner-summary.png` is reserved for the Collection Runner summary and sorts first.

## Checklist

Set the environment to **SQMS Local**, open each request in the order below, press **Send**, and
screenshot the window with **Test Results** open (it should read *All tests passed* with 3–4 rows).

| # | Save as | Request | Report row |
| --- | --- | --- | --- |
| — | `00-runner-summary.png` | Collection → **Run** → summary: 29 requests, 0 failed · 92 assertions, 0 failed | §3 run summary |
| 1 | `01-login-as-student-success.png` | 01 Login as student (success) | 1 |
| 2 | `02-login-with-wrong-password-failure.png` | 02 Login with wrong password (failure) | 2 |
| 3 | `03-login-as-student-again.png` | 03 Login as student again | 3 |
| 4 | `04-get-all-queries-as-student-forbidden.png` | 04 GET all queries as student (forbidden) | 4 |
| 5 | `05-post-new-query-success.png` | 05 POST new query (success) | 5 |
| 6 | `06-post-new-query-with-invalid-data-failure.png` | 06 POST new query with invalid data (failure) | 6 |
| 7 | `07-get-own-query-by-id-success.png` | 07 GET own query by id (success) | 7 |
| 8 | `08-get-query-that-does-not-exist-failure.png` | 08 GET query that does not exist (failure) | 8 |
| 9 | `09-get-another-students-query-forbidden.png` | 09 GET another student's query (forbidden) | 9 |
| 10 | `10-post-response-as-owner-success.png` | 10 POST response as owner (success) | 10 |
| 11 | `11-post-empty-response-failure.png` | 11 POST empty response (failure) | 11 |
| 12 | `12-post-response-to-missing-query-failure.png` | 12 POST response to missing query (failure) | 12 |
| 13 | `13-put-status-as-student-forbidden.png` | 13 PUT status as student (forbidden) | 13 |
| 14 | `14-delete-as-student-forbidden.png` | 14 DELETE as student (forbidden) | 14 |
| 15 | `15-get-all-queries-without-logging-in-unauthorized.png` | 15 GET all queries without logging in (unauthorized) | 15 |
| 16 | `16-login-as-staff-success.png` | 16 Login as staff (success) | 16 |
| 17 | `17-get-all-queries-as-staff-success.png` | 17 GET all queries as staff (success) | 17 |
| 18 | `18-put-status-to-in-progress-success.png` | 18 PUT status to In Progress (success) | 18 |
| 19 | `19-put-invalid-status-failure.png` | 19 PUT invalid status (failure) | 19 |
| 20 | `20-put-status-on-missing-query-failure.png` | 20 PUT status on missing query (failure) | 20 |
| 21 | `21-put-status-on-another-departments-query-forbidden.png` | 21 PUT status on another department's query (forbidden) | 21 |
| 22 | `22-post-internal-note-as-staff-success.png` | 22 POST internal note as staff (success) | 22 |
| 23 | `23-get-query-as-staff-shows-internal-note-success.png` | 23 GET query as staff shows internal note (success) | 23 |
| 24 | `24-delete-as-staff-forbidden.png` | 24 DELETE as staff (forbidden) | 24 |
| 25 | `25-login-as-admin-success.png` | 25 Login as admin (success) | 25 |
| 26 | `26-get-queries-per-status-bonus-endpoint.png` | 26 GET queries per status (bonus endpoint) | 26 |
| 27 | `27-delete-missing-query-failure.png` | 27 DELETE missing query (failure) | 27 |
| 28 | `28-delete-query-success.png` | 28 DELETE query (success) | 28 |
| 29 | `29-get-deleted-query-failure.png` | 29 GET deleted query (failure) | 29 |

## Where they go in the report

- `00-runner-summary.png` goes under the run summary line in **§3 Results table**.
- `01-…png` to `29-…png` go into the **§7 Screenshots** gallery at the end of the report, in that
  numeric order, each captioned with its request number and name so it lines up with §3.

Requests 1 and 3 sign in as the student, 16 as staff and 25 as admin, so keep the order — the saved
`SQMS.Auth` cookie carries from request to request.

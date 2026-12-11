# Test plan

## 1. Automated tests (`dotnet test`)

xUnit with the EF Core in-memory provider; every test builds its own database.

| Area | Test class | Focus |
|---|---|---|
| Service requests | `ServiceRequestServiceTests` | creation, ownership, valid and invalid status transitions, rejection reason, cancellation |
| Appointments | `AppointmentServiceTests` | capacity, duplicates, cancelled bookings freeing capacity, past slots, inactive services, six-hour rule, other student's appointment, no-show timing, department scope, check-in / complete flow, default capacity 10 |
| Complaints | `ComplaintServiceTests` | submitted without department, assignment, inactive department, other department forbidden, valid and skipped steps, staff views by role |
| Notifications and dashboard | `NotificationAndDashboardTests` | users see and change only their own notifications, dashboard counts |

The in-memory provider does not enforce transactions or the filtered unique index, so concurrency is verified by hand (M-09).

## 2. Manual tests

Start the API in Development so the demo data exists (see README). Use Swagger or the front end.

| ID | Steps | Expected |
|---|---|---|
| M-01 | Sign in with `student@usms.edu` / `Student@123` | Token and role Student returned; wrong password gives 401 with a generic message |
| M-02 | Call `GET /api/services` without a token | 401 |
| M-03 | As the student call `GET /api/dashboard` and `PUT /api/services/1/information` | Both 403 |
| M-04 | As Admin create an Employee with a department; sign in as that employee | Employee sees only that department's requests; creating an Employee without a department returns 400 |
| M-05 | As Admin deactivate a service | It disappears for students; old requests still show it; new requests for it are rejected |
| M-06 | As Admin edit a service's information, then open it as the student | Student sees the new text |
| M-07 | As the student submit a Certificate Request, then as the employee move it Submitted -> Under Review -> Approved | Student sees the progress tracker and receives notifications; cancel is no longer offered after review starts |
| M-08 | As the employee reject a request without a reason | 400; with a reason the student sees it |
| M-09 | Create a slot with capacity 1; book it from two browsers at the same time (Swagger "Try it out" twice) | One booking succeeds, the other gets 409 |
| M-10 | Open `/swagger`, press Authorize, paste a token | Endpoints are documented with XML comments and callable |
| M-11 | Send an invalid body (e.g. empty title in a complaint) | 400 with a readable message and no internal details |
| M-12 | Resize the browser to phone width, walk through every page | Layout stays usable, status and next actions are visible |

## 3. Acceptance criteria (SRS section 10)

Each criterion maps to the tests above: student isolation (M-03, `CancelAsync_OtherStudents...`), department isolation
(`CheckInAsync_OtherDepartment...`), request cancellation (request tests), capacity and overbooking
(`BookAsync_SlotFull...`, M-09), default capacity (`CreateSlotAsync_Default...`), cancellation window, no queue tickets
(by design), complaints (`ComplaintServiceTests`), service information (M-06), dashboard from real data
(`GetAsync_CountsRealData`), Swagger and validation (M-10, M-11).
